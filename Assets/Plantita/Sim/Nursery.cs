using System;
using System.Collections.Generic;
using System.Linq;
using Plantita.Sim.Climate;
using Plantita.Sim.Economy;
using Plantita.Sim.Events;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Progression;
using Plantita.Sim.Rooms;
using Plantita.Sim.Sales;
using Plantita.Sim.Timing;
using Plantita.Sim.Upgrades;

namespace Plantita.Sim
{
    /// <summary>
    /// The nursery business wired to the glasshouse: money, reputation, tiers, the calendar and weather, the energy
    /// market, upgrades, the supplier, the order board, the weekly market, events, the stock room and the plant shop.
    /// Grows the benches and runs up the heating each tick, checks for promotion and events and serves the shop's
    /// customers each dawn, tops the order board up each Monday, bills the week every Sunday night and fills orders
    /// from ready trays on the benches and in the stock room.
    /// </summary>
    public sealed class Nursery
    {
        public const string MainZoneName = "Glasshouse";

        private readonly IEconomySettings settings;
        private bool wasBust;

        // Slots owned when the game began; the price of each extra slot counts up from here.
        private readonly int startingSlots;

        public Nursery(Simulation simulation, int benchWidth, int benchDepth, IEconomySettings settings,
            IClimateSettings climateSettings, IEnumerable<ISpeciesDefinition> catalogue, int seed,
            IEnumerable<IUpgradeDefinition> upgrades = null, IEnumerable<ITierDefinition> tiers = null,
            IEnumerable<IEventDefinition> events = null)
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
            Tiers = new NurseryTiers(tiers);
            Supplier = new Supplier(Wallet, catalogue, Unlocks) { TierAllows = Tiers.Allows };
            Day = new DayCycle(() => settings.DayLengthSeconds);
            Calendar = new Calendar(Day);
            Weather = new Weather(climateSettings, Calendar, seeds.Next());
            Ledger = new WeeklyLedger(Wallet);

            var zone = new Zone(MainZoneName, settings.StartingHeatTarget, climateSettings.SolarGainAtFullSun);
            Glasshouse = new Glasshouse(benchWidth, benchDepth, zone, settings, seeds.Next()) { Supplier = Supplier };

            Orders = new OrderBoard(settings, seeds.Next(), () => Supplier.AllowedSpecies,
                () => Reputation[ReputationTrack.Supermarket]) { SupermarketsOpen = () => Tiers.SupermarketsOpen };
            Energy = new EnergyMarket(settings, Calendar, seeds.Next());
            Costs = new RunningCosts(settings, Wallet, Glasshouse, Energy);

            Upgrades = new OwnedUpgrades(Wallet, upgrades) { TierAllows = Tiers.Allows };
            Market = new WeeklyMarket(settings, Wallet, Glasshouse, Reputation, Calendar);
            Effects = new TimedEffects();
            Events = new EventDirector(this, settings, events, seeds.Next());
            StockRoom = new Shelves(() => settings.StockRoomSlots + (int)Math.Round(Upgrades.NurseryTotal(UpgradeEffect.StockRoomSlots)));
            Shop = new PlantShop(settings, settings, Calendar, seeds.Next())
            {
                IsOwned = () => Upgrades.HasNurseryEffect(UpgradeEffect.PlantShop),
                FootfallMultiplier = () => Upgrades.NurseryMultiplier(UpgradeEffect.ShopFootfall),
            };
            Supplier.PlugPriceMultiplier = () => Effects.PlugPriceMultiplier;
            Effects.Changed += () => zone.HeatingWorks = !Effects.IsHeatingBroken;
            Wallet.Transacted += OnTransacted;
            Glasshouse.Modifiers = Upgrades;
            Costs.EnergyUse = Upgrades;
            Energy.HasFixedPrice = () => Upgrades.HasFixedEnergyPrice;
            Orders.ExtraLocalShopOrders = () => (int)Math.Round(Upgrades.NurseryTotal(UpgradeEffect.LocalShopOrders));

            Glasshouse.TrayStageReached += tray => Unlocks.RecordGrown(tray.Species, tray.Stage);
            Calendar.DayStarted += OnDayStarted;
            Calendar.WeekEnded += OnWeekEnded;
            simulation.Clock.Ticked += OnTicked;

            Glasshouse.KeepOwnedBlock(settings.StartingBenchWidth, settings.StartingBenchDepth);
            startingSlots = Glasshouse.CountOwnedSlots();
            PlaceStarterKit();
            Orders.TopUp();
        }

        public Wallet Wallet { get; }
        public Reputation Reputation { get; }
        public Supplier Supplier { get; }
        public StockUnlocks Unlocks { get; }
        public DayCycle Day { get; }
        public Calendar Calendar { get; }
        public Weather Weather { get; }
        public EnergyMarket Energy { get; }
        public RunningCosts Costs { get; }
        public WeeklyLedger Ledger { get; }
        public OwnedUpgrades Upgrades { get; }
        public NurseryTiers Tiers { get; }
        public WeeklyMarket Market { get; }

        /// <summary>Events in the alert stack and the director that offers them.</summary>
        public EventDirector Events { get; }

        /// <summary>Ready trays waiting off the benches for an order.</summary>
        public Shelves StockRoom { get; }

        /// <summary>The nursery's own shop, once bought.</summary>
        public PlantShop Shop { get; }

        /// <summary>Effects of events that last some days, such as a frost or a broken boiler.</summary>
        public TimedEffects Effects { get; }

        /// <summary>°C outside now, with any event's change to the weather.</summary>
        public double OutsideTemperature => Weather.OutsideTemperature + Effects.OutsideTemperatureChange;

        /// <summary>How fast trays dry out now, with any event's change to the weather.</summary>
        public double DryingRate => Weather.DryingRate * Effects.DryingMultiplier;

        /// <summary>Pence taken from sales of every kind since the game began.</summary>
        public int LifetimeSales { get; private set; }
        public Glasshouse Glasshouse { get; }
        public OrderBoard Orders { get; }

        /// <summary>Overdrawn with nothing growing or for sale and no mother plant: offered a Fresh Start.</summary>
        public bool IsBust => Wallet.IsOverdrawn && Glasshouse.Slots.All(s => s.IsEmpty) &&
                              StockRoom.Trays.Count == 0 && Shop.Shelves.Trays.Count == 0;

        /// <summary>Share of each reputation track lost on a Fresh Start, from 0 to 1.</summary>
        public double FreshStartReputationLoss => Math.Max(0, Math.Min(1, settings.FreshStartReputationLoss));

        /// <summary>Fresh Starts taken since the game began.</summary>
        public int FreshStarts { get; private set; }

        /// <summary>Raised at the start of a day when the nursery has just gone bust.</summary>
        public event Action BecameBust;

        /// <summary>Raised after a Fresh Start.</summary>
        public event Action FreshStarted;

        /// <summary>
        /// Starts again in the same nursery: the benches, stock room and shop shelves are cleared, the debt is written
        /// off, reputation takes a cut and the starter kit goes back on the benches. Bench slots, upgrades, unlocks and
        /// the tier are kept.
        /// </summary>
        public void FreshStart()
        {
            Glasshouse.ClearAll();
            StockRoom.Clear();
            Shop.Shelves.Clear();
            Wallet.WriteOffOverdraft();
            var keep = 1 - FreshStartReputationLoss;
            foreach (ReputationTrack track in Enum.GetValues(typeof(ReputationTrack)))
                Reputation.Change(track, (int)Math.Round(Reputation[track] * keep) - Reputation[track]);
            PlaceStarterKit();
            FreshStarts++;
            wasBust = false;
            FreshStarted?.Invoke();
        }

        /// <summary>Raised after an order is filled and paid for.</summary>
        public event Action<Order> OrderFilled;

        /// <summary>Raised at the end of each week, after its bills, with that week's accounts.</summary>
        public event Action<WeekReport> WeekReported;

        /// <summary>The accounts for the last week that ended, or null during the first week.</summary>
        public WeekReport LastWeek { get; private set; }

        /// <summary>What the next bench slot beyond the starting block costs, in pence.</summary>
        public int NextBenchSlotPrice =>
            Pricing.RoundToPounds(settings.FirstExtraBenchSlotPrice *
                                  Math.Pow(settings.ExtraBenchSlotPriceGrowth, Glasshouse.CountOwnedSlots() - startingSlots));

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
            if (!Wallet.TrySpend(NextBenchSlotPrice, MoneyReason.BenchSlots))
                return SlotActionResult.NotEnoughMoney;

            Glasshouse.SetOwned(slot, true);
            return SlotActionResult.SlotBought;
        }

        /// <summary>Fits a bench upgrade, such as heat mats, to the bench (row of slots) this slot is on.</summary>
        public SlotActionResult TryFitUpgrade(IUpgradeDefinition upgrade, SlotCoord coord)
        {
            if (Glasshouse.GetSlot(coord) == null)
                return SlotActionResult.OutOfBounds;

            return Upgrades.TryFit(upgrade, coord.Z) switch
            {
                UpgradePurchase.Bought => SlotActionResult.UpgradeFitted,
                UpgradePurchase.NotEnoughMoney => SlotActionResult.NotEnoughMoney,
                _ => SlotActionResult.NotAvailable,
            };
        }

        /// <summary>Moves a ready tray from its bench slot into the stock room.</summary>
        public RoomMove TryMoveToStockRoom(SlotCoord coord) => MoveFromBench(coord, StockRoom, false);

        /// <summary>Moves a ready tray from its bench slot onto the shop's shelves.</summary>
        public RoomMove TryMoveToShop(SlotCoord coord) => MoveFromBench(coord, Shop.Shelves, true);

        /// <summary>Moves a tray from the stock room onto the shop's shelves.</summary>
        public RoomMove TryMoveStockToShop(Tray tray) => MoveBetween(tray, StockRoom, Shop.Shelves, true);

        /// <summary>Moves a tray from the shop's shelves back to the stock room.</summary>
        public RoomMove TryMoveShopToStock(Tray tray) => MoveBetween(tray, Shop.Shelves, StockRoom, false);

        private RoomMove MoveFromBench(SlotCoord coord, Shelves to, bool toShop)
        {
            var slot = Glasshouse.GetSlot(coord);
            if (slot?.Tray == null)
                return RoomMove.NothingToMove;
            if (!slot.Tray.IsReadyToSell)
                return RoomMove.NotReady;
            if (toShop && !Shop.IsTrading)
                return RoomMove.ShopClosed;
            if (!to.HasRoom)
                return RoomMove.NoRoom;

            to.TryAdd(Glasshouse.TakeTray(slot));
            return RoomMove.Moved;
        }

        private RoomMove MoveBetween(Tray tray, Shelves from, Shelves to, bool toShop)
        {
            if (tray == null || !from.Contains(tray))
                return RoomMove.NothingToMove;
            if (toShop && !Shop.IsTrading)
                return RoomMove.ShopClosed;
            if (!to.HasRoom)
                return RoomMove.NoRoom;

            from.Remove(tray);
            to.TryAdd(tray);
            return RoomMove.Moved;
        }

        /// <summary>Plants on ready trays, on the benches or in the stock room, that an order would take.</summary>
        public int CountPlantsFor(Order order)
        {
            var count = 0;
            foreach (var source in SourcesFor(order))
                count += source.Tray.Count;
            return count;
        }

        public bool CanFill(Order order) => order != null && CountPlantsFor(order) >= order.Quantity;

        /// <summary>
        /// Fills a whole order from ready trays on the benches and in the stock room, and pays for it. The order pays the
        /// same whatever the plants' stars,
        /// so the lowest qualifying stars go first and the best plants are kept for orders that need them; within that,
        /// the smallest trays go first to free their slots.
        /// </summary>
        public bool TryFillOrder(Order order)
        {
            if (order == null || !CanFill(order) || !Orders.Contains(order))
                return false;

            var sources = new List<SaleSource>(SourcesFor(order));
            sources.Sort((a, b) => a.Tray.QualityStars != b.Tray.QualityStars
                ? a.Tray.QualityStars.CompareTo(b.Tray.QualityStars)
                : a.Tray.Count.CompareTo(b.Tray.Count));

            var stillWanted = order.Quantity;
            foreach (var source in sources)
            {
                var taken = Math.Min(stillWanted, source.Tray.Count);
                if (source.Slot != null)
                    Glasshouse.RemovePlants(source.Slot, taken);
                else
                    StockRoom.RemovePlants(source.Tray, taken);
                stillWanted -= taken;
                if (stillWanted == 0)
                    break;
            }

            Wallet.Earn(order.Price, MoneyReason.Sales);
            if (order.Channel == SalesChannel.Supermarket)
                Reputation.Change(ReputationTrack.Supermarket, settings.ReputationGainPerSupermarketOrder);
            else
                Reputation.Change(ReputationTrack.Independent, settings.ReputationGainPerLocalShopOrder);
            Orders.Remove(order);
            OrderFilled?.Invoke(order);
            return true;
        }

        /// <summary>A tray an order can take plants from: on a bench slot, or in the stock room when Slot is null.</summary>
        private readonly struct SaleSource
        {
            public SaleSource(Tray tray, BenchSlot slot)
            {
                Tray = tray;
                Slot = slot;
            }

            public Tray Tray { get; }
            public BenchSlot Slot { get; }
        }

        private IEnumerable<SaleSource> SourcesFor(Order order)
        {
            if (order == null)
                yield break;
            foreach (var slot in Glasshouse.Slots)
                if (IsSellableFor(slot.Tray, order))
                    yield return new SaleSource(slot.Tray, slot);
            foreach (var tray in StockRoom.Trays)
                if (IsSellableFor(tray, order))
                    yield return new SaleSource(tray, null);
        }

        private static bool IsSellableFor(Tray tray, Order order) =>
            tray != null && tray.IsReadyToSell && order.Takes(tray.Species, tray.QualityStars);

        private void OnTicked(long tick)
        {
            Day.Advance(SimClock.SecondsPerTick);

            var dayLength = settings.DayLengthSeconds;
            if (dayLength <= 0)
                return;

            var days = SimClock.SecondsPerTick / dayLength;
            Glasshouse.Grow(days, OutsideTemperature, Weather.Daylight, DryingRate);
            Costs.Accrue(days, OutsideTemperature, Weather.Daylight);
            StockRoom.Age(days);
            Shop.Shelves.Age(days);
        }

        private void OnTransacted(MoneyReason reason, int signedAmount)
        {
            if (reason == MoneyReason.Sales && signedAmount > 0)
                LifetimeSales += signedAmount;
            else if (reason == MoneyReason.Stock && signedAmount < 0)
                Reputation.Change(ReputationTrack.Supplier, settings.SupplierReputationPerPurchase);
        }

        private void OnDayStarted()
        {
            Effects.CountDown();
            Tiers.Check(this);
            if (Calendar.Weekday == Weekday.Monday)
                Orders.TopUp();
            Events.OnDayStarted();
            Shop.ServeDay(Wallet, Reputation);

            var bust = IsBust;
            if (bust && !wasBust)
                BecameBust?.Invoke();
            wasBust = bust;
        }

        private void OnWeekEnded(int week)
        {
            Costs.BillWeek(Upgrades.WeeklyCost);
            Shop.CloseWeek(Wallet);
            Reputation.Change(ReputationTrack.Supplier, Wallet.IsOverdrawn
                ? -settings.SupplierReputationLostPerWeekOverdrawn
                : settings.SupplierReputationPerWeekPaid);
            LastWeek = Ledger.Close(week);
            WeekReported?.Invoke(LastWeek);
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
