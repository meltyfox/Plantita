using System;
using System.Collections.Generic;
using Plantita.Sim.Climate;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;
using Plantita.Sim.Timing;

namespace Plantita.Sim
{
    /// <summary>Plants sold from one tray in one go.</summary>
    public readonly struct TraySale
    {
        public TraySale(ISpeciesDefinition species, int count, int stars, SalesChannel channel, int moneyEarned, Contract contract)
        {
            Species = species;
            Count = count;
            Stars = stars;
            Channel = channel;
            MoneyEarned = moneyEarned;
            Contract = contract;
        }

        public ISpeciesDefinition Species { get; }
        public int Count { get; }
        public int Stars { get; }
        public SalesChannel Channel { get; }

        /// <summary>Pence paid for these plants.</summary>
        public int MoneyEarned { get; }

        /// <summary>The supermarket contract delivered to, or null.</summary>
        public Contract Contract { get; }
    }

    /// <summary>
    /// The nursery business wired to the glasshouse: money, reputation, the calendar and weather, the supplier,
    /// supermarket contracts and the independent buyer. Grows the benches each tick and runs sales and contracts each day.
    /// </summary>
    public sealed class Nursery
    {
        public const string MainZoneName = "Glasshouse";

        private readonly IEconomySettings settings;

        // Slots owned when the game began; the price of each extra slot counts up from here.
        private readonly int startingSlots;

        public Nursery(Simulation simulation, int benchWidth, int benchDepth, IEconomySettings settings,
            IClimateSettings climateSettings, IEnumerable<ISpeciesDefinition> catalogue, int seed)
        {
            if (simulation == null)
                throw new ArgumentNullException(nameof(simulation));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (climateSettings == null)
                throw new ArgumentNullException(nameof(climateSettings));

            // Each random stream gets its own seed so adding a draw to one never changes another.
            var seeds = new Random(seed);

            Wallet = new Wallet(settings.StartingMoney);
            Reputation = new Reputation();
            Unlocks = new StockUnlocks();
            Supplier = new Supplier(Wallet, catalogue, Unlocks);
            Day = new DayCycle(() => settings.DayLengthSeconds);
            Calendar = new Calendar(Day);
            Weather = new Weather(climateSettings, Calendar, seeds.Next());

            var zone = new Zone(MainZoneName, settings.StartingHeatTarget, climateSettings.SolarGainAtFullSun);
            Glasshouse = new Glasshouse(benchWidth, benchDepth, zone, settings, seeds.Next()) { Supplier = Supplier };

            Contracts = new ContractBoard(settings, new ContractGenerator(settings, seeds.Next()),
                () => Supplier.Catalogue, () => Reputation.Value);
            Buyer = new IndependentBuyer(settings, seeds.Next());

            Glasshouse.TrayStageReached += tray => Unlocks.RecordGrown(tray.Species, tray.Stage);
            Contracts.DeliveryFellDue += OnDeliveryFellDue;
            Buyer.LineFilled += _ => Reputation.Change(settings.ReputationGainPerWishListLineFilled);
            Calendar.DayStarted += OnDayStarted;
            simulation.Clock.Ticked += OnTicked;

            Glasshouse.KeepOwnedBlock(settings.StartingBenchWidth, settings.StartingBenchDepth);
            startingSlots = Glasshouse.CountOwnedSlots();
            PlaceStarterKit();
            Buyer.PostNewWishList(Supplier.Catalogue);
            Contracts.StartDay();
        }

        public Wallet Wallet { get; }
        public Reputation Reputation { get; }
        public Supplier Supplier { get; }
        public StockUnlocks Unlocks { get; }
        public DayCycle Day { get; }
        public Calendar Calendar { get; }
        public Weather Weather { get; }
        public Glasshouse Glasshouse { get; }
        public ContractBoard Contracts { get; }
        public IndependentBuyer Buyer { get; }

        /// <summary>Raised after every sale, to any channel.</summary>
        public event Action<TraySale> TraySold;

        /// <summary>Raised when a short contract delivery is fined, with the pence actually taken.</summary>
        public event Action<DeliveryDue, int> ShortDeliveryFined;

        /// <summary>Delivers as much of a ready tray as one particular contract still wants this period.</summary>
        /// <summary>What the next bench slot beyond the starting block costs, in pence.</summary>
        public int NextBenchSlotPrice =>
            (int)Math.Round(settings.FirstExtraBenchSlotPrice *
                            Math.Pow(settings.ExtraBenchSlotPriceGrowth, Glasshouse.CountOwnedSlots() - startingSlots),
                MidpointRounding.AwayFromZero);

        /// <summary>Whether any bench slot is still left to buy.</summary>
        public bool HasBenchSlotsToBuy => Glasshouse.CountOwnedSlots() < Glasshouse.Slots.Count;

        /// <summary>Buys one more bench slot, the one the player chose.</summary>
        public SlotActionResult TryBuyBenchSlot(SlotCoord coord)
        {
            var slot = Glasshouse.GetSlot(coord);
            if (slot == null)
                return SlotActionResult.OutOfBounds;
            if (slot.IsOwned)
                return SlotActionResult.NotAvailable;
            if (!Wallet.TrySpend(NextBenchSlotPrice))
                return SlotActionResult.NotEnoughMoney;

            Glasshouse.SetOwned(slot, true);
            return SlotActionResult.SlotBought;
        }

        public SlotActionResult TrySellToContract(SlotCoord coord, Contract contract)
        {
            if (!TryGetSellableTray(coord, out var slot, out var failure))
                return failure;

            var tray = slot.Tray;
            if (contract == null || !contract.Accepts(tray.Species, tray.QualityStars))
                return SlotActionResult.NoBuyerWantsIt;

            var delivered = Contracts.Deliver(contract, tray.Species, tray.QualityStars, tray.Count);
            CompleteSale(slot, delivered, SalesChannel.Supermarket, contract.PricePerPlant, contract);
            return SlotActionResult.Sold;
        }

        /// <summary>Sells as much of a ready tray as the independent buyer's wish list still wants.</summary>
        public SlotActionResult TrySellToBuyer(SlotCoord coord)
        {
            if (!TryGetSellableTray(coord, out var slot, out var failure))
                return failure;

            var tray = slot.Tray;
            var price = Buyer.PricePerPlant(tray.Species, tray.QualityStars);
            var bought = Buyer.Buy(tray.Species, tray.QualityStars, tray.Count);
            if (bought == 0)
                return SlotActionResult.NoBuyerWantsIt;

            CompleteSale(slot, bought, SalesChannel.IndependentBuyer, price, null);
            return SlotActionResult.Sold;
        }

        private bool TryGetSellableTray(SlotCoord coord, out BenchSlot slot, out SlotActionResult failure)
        {
            slot = Glasshouse.GetSlot(coord);
            failure = slot == null ? SlotActionResult.OutOfBounds
                : slot.IsEmpty ? SlotActionResult.SlotEmpty
                : slot.Tray == null ? SlotActionResult.NotAvailable
                : !slot.Tray.IsReadyToSell ? SlotActionResult.NotReady
                : SlotActionResult.Sold;
            return failure == SlotActionResult.Sold;
        }

        private void CompleteSale(BenchSlot slot, int count, SalesChannel channel, int pricePerPlant, Contract contract)
        {
            var tray = slot.Tray;
            var sale = new TraySale(tray.Species, count, tray.QualityStars, channel, count * pricePerPlant, contract);
            Glasshouse.RemovePlants(slot, count);
            Wallet.Earn(sale.MoneyEarned);
            TraySold?.Invoke(sale);
        }

        private void OnTicked(long tick)
        {
            Day.Advance(SimClock.SecondsPerTick);

            var dayLength = settings.DayLengthSeconds;
            if (dayLength <= 0)
                return;

            Glasshouse.Grow(SimClock.SecondsPerTick / dayLength,
                Weather.OutsideTemperature, Weather.Daylight, Weather.DryingRate);
        }

        private void OnDayStarted()
        {
            if (Calendar.Weekday == Weekday.Monday)
                Buyer.PostNewWishList(Supplier.Catalogue);

            Contracts.StartDay();
        }

        private void OnDeliveryFellDue(DeliveryDue due)
        {
            if (due.Shortfall <= 0)
            {
                Reputation.Change(settings.ReputationGainPerFullDelivery);
                return;
            }

            Reputation.Change(-settings.ReputationLossPerShortDelivery);

            // Capped at the current balance because the wallet never goes below zero.
            var fine = Pricing.RoundMoney(due.Shortfall * due.Contract.PricePerPlant * settings.ShortDeliveryFineFraction);
            var taken = Math.Min(Math.Max(0, fine), Wallet.Money);
            Wallet.TrySpend(taken);
            ShortDeliveryFined?.Invoke(due, taken);
        }

        /// <summary>A free mother plant in the front-left slot and a free tray of its cuttings next to it.</summary>
        private void PlaceStarterKit()
        {
            var species = settings.StarterSpecies;
            if (species == null)
                return;

            var motherCoord = new SlotCoord(0, 0);
            Glasshouse.TryPlaceFreeMotherPlant(motherCoord, species);

            var traySlots = Glasshouse.FindNearestEmptySlots(motherCoord, 1);
            if (traySlots.Count > 0)
                Glasshouse.TryPlaceFreeTray(traySlots[0].Coord, species, PropagationSource.Cutting,
                    Math.Max(1, species.GetPlantsPerSlot(GrowthStage.Propagating)));
        }
    }
}
