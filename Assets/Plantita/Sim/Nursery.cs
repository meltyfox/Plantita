using System;
using System.Collections.Generic;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Orders;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Sim
{
    /// <summary>What happened to one harvested plant: which order took it, or what it sold for loose.</summary>
    public readonly struct HarvestSale
    {
        public HarvestSale(Harvest harvest, Order order, int moneyEarned)
        {
            Harvest = harvest;
            Order = order;
            MoneyEarned = moneyEarned;
        }

        public Harvest Harvest { get; }

        /// <summary>The order the plant went to, or null if it was sold loose.</summary>
        public Order Order { get; }

        /// <summary>Paid for this plant right now: the loose price, the whole reward if it completed an order, else 0.</summary>
        public int MoneyEarned { get; }
    }

    /// <summary>
    /// The business side of the game, wired to a greenhouse: money, reputation, orders, days and the seed shop.
    /// Harvests are delivered to orders automatically, so a phone player taps once per plant, not once per plant and once per order.
    /// </summary>
    public sealed class Nursery
    {
        private readonly IEconomySettings settings;
        private List<ISpeciesDefinition> unlockedSpecies;

        public Nursery(Simulation simulation, GreenhouseGrid grid, IEconomySettings settings,
            IEnumerable<ISpeciesDefinition> catalogue, int orderSeed)
        {
            if (simulation == null)
                throw new ArgumentNullException(nameof(simulation));
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));

            Wallet = new Wallet(settings.StartingMoney);
            Reputation = new Reputation();
            Shop = new SeedShop(Wallet, catalogue);
            Day = new DayCycle(() => settings.DayLengthSeconds);
            Orders = new OrderBoard(settings, new OrderGenerator(settings, orderSeed), () => unlockedSpecies, () => Reputation.Value);

            unlockedSpecies = Shop.GetUnlockedSpecies();
            Shop.SpeciesUnlocked += _ => unlockedSpecies = Shop.GetUnlockedSpecies();

            Orders.OrderFilled += order => Reputation.Change(settings.ReputationGainPerFilledOrder);
            Orders.OrderExpired += order => Reputation.Change(-settings.ReputationLossPerMissedOrder);

            grid.SeedSupplier = Shop;
            grid.Harvested += OnHarvested;
            simulation.Clock.Ticked += OnTicked;
        }

        public GreenhouseGrid Grid { get; }
        public Wallet Wallet { get; }
        public Reputation Reputation { get; }
        public SeedShop Shop { get; }
        public DayCycle Day { get; }
        public OrderBoard Orders { get; }

        /// <summary>Raised after every harvest has been delivered or sold.</summary>
        public event Action<HarvestSale> HarvestSold;

        private void OnTicked(long tick)
        {
            Day.Advance(SimClock.SecondsPerTick);
            Orders.Advance(SimClock.SecondsPerTick);
        }

        private void OnHarvested(Plot plot, Harvest harvest)
        {
            var order = Orders.Deliver(harvest.Species, harvest.QualityStars);
            var earned = order == null
                ? Pricing.SellPrice(harvest.Species, harvest.QualityStars, settings)
                : order.IsComplete ? order.Reward : 0;

            Wallet.Earn(earned);
            HarvestSold?.Invoke(new HarvestSale(harvest, order, earned));
        }
    }
}
