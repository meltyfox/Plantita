using System;
using System.Collections.Generic;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Sales
{
    /// <summary>
    /// The orders from supermarkets and local shops. Each channel's board tops up to its limit at the start of every
    /// week, and an order stays until it's filled or binned. Seeded, so a given seed and sequence of calls always
    /// posts the same orders.
    /// </summary>
    public sealed class OrderBoard
    {
        private readonly List<Order> orders = new List<Order>();
        private readonly IEconomySettings settings;
        private readonly Func<IReadOnlyList<ISpeciesDefinition>> getAvailableSpecies;
        private readonly Func<int> getReputation;
        private readonly Random random;
        private int nextId = 1;

        public OrderBoard(IEconomySettings settings, int seed,
            Func<IReadOnlyList<ISpeciesDefinition>> getAvailableSpecies, Func<int> getReputation)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.getAvailableSpecies = getAvailableSpecies ?? throw new ArgumentNullException(nameof(getAvailableSpecies));
            this.getReputation = getReputation ?? throw new ArgumentNullException(nameof(getReputation));
            random = new Random(seed);
        }

        /// <summary>Whether supermarkets post orders yet. They're skipped at each top-up until it says so.</summary>
        public Func<bool> SupermarketsOpen { get; set; } = () => true;

        /// <summary>Extra local shop orders the board tops up to, such as from owning a van.</summary>
        public Func<int> ExtraLocalShopOrders { get; set; } = () => 0;

        /// <summary>Every order, oldest first.</summary>
        public IReadOnlyList<Order> Orders => orders;

        public event Action<Order> OrderPosted;

        /// <summary>Raised when an order leaves the board, filled or binned.</summary>
        public event Action<Order> OrderRemoved;

        public bool Contains(Order order) => orders.Contains(order);

        public IEnumerable<Order> OrdersFrom(SalesChannel channel)
        {
            foreach (var order in orders)
                if (order.Channel == channel)
                    yield return order;
        }

        /// <summary>Called at the start of each week: posts new orders until each board is full.</summary>
        public void TopUp()
        {
            var species = getAvailableSpecies();
            if (species == null || species.Count == 0)
                return;

            if (SupermarketsOpen())
                TopUp(SalesChannel.Supermarket, settings.MaxSupermarketOrders, species);
            TopUp(SalesChannel.IndependentBuyer, settings.MaxLocalShopOrders + Math.Max(0, ExtraLocalShopOrders()), species);
        }

        /// <summary>Puts an order on the board, beside whatever the weekly top-up posts.</summary>
        public void Post(Order order)
        {
            if (order == null || orders.Contains(order))
                return;
            orders.Add(order);
            OrderPosted?.Invoke(order);
        }

        /// <summary>Takes an order the player doesn't want off the board. A new one comes at the start of next week.</summary>
        public bool Bin(Order order) => Remove(order);

        /// <summary>Most plants a supermarket order may ask for at this reputation.</summary>
        public int MaxSupermarketPlantsFor(int reputation) =>
            Math.Max(1, settings.BaseSupermarketOrderPlants + (int)(reputation * Math.Max(0, settings.SupermarketOrderPlantsPerReputation)));

        internal bool Remove(Order order)
        {
            if (order == null || !orders.Remove(order))
                return false;
            OrderRemoved?.Invoke(order);
            return true;
        }

        private void TopUp(SalesChannel channel, int max, IReadOnlyList<ISpeciesDefinition> species)
        {
            var count = 0;
            foreach (var _ in OrdersFrom(channel))
                count++;

            for (; count < max; count++)
            {
                Post(Create(channel, species));
            }
        }

        private Order Create(SalesChannel channel, IReadOnlyList<ISpeciesDefinition> availableSpecies)
        {
            var species = availableSpecies[random.Next(availableSpecies.Count)];
            int quantity;
            if (channel == SalesChannel.Supermarket)
            {
                // Supermarkets buy in bulk: at least half of what the nursery's reputation allows.
                var max = MaxSupermarketPlantsFor(getReputation());
                quantity = random.Next(Math.Max(1, max / 2), max + 1);
            }
            else
            {
                quantity = random.Next(1, Math.Max(1, settings.MaxLocalShopOrderPlants) + 1);
            }

            var minStars = random.Next(HarvestQuality.MinStars, HarvestQuality.MaxStars + 1);
            var price = Pricing.OrderPrice(species, quantity, minStars, channel, settings);
            return new Order(nextId++, channel, species, quantity, minStars, price);
        }
    }
}
