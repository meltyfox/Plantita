using System;
using System.Collections.Generic;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Orders
{
    /// <summary>The open orders: counts down their deadlines, posts new ones while there is room, and takes deliveries.</summary>
    public sealed class OrderBoard
    {
        private readonly List<Order> open = new List<Order>();
        private readonly IEconomySettings settings;
        private readonly OrderGenerator generator;
        private readonly Func<IReadOnlyList<ISpeciesDefinition>> getAvailableSpecies;
        private readonly Func<int> getReputation;
        private double secondsUntilNextOrder;

        public OrderBoard(
            IEconomySettings settings,
            OrderGenerator generator,
            Func<IReadOnlyList<ISpeciesDefinition>> getAvailableSpecies,
            Func<int> getReputation)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.generator = generator ?? throw new ArgumentNullException(nameof(generator));
            this.getAvailableSpecies = getAvailableSpecies ?? throw new ArgumentNullException(nameof(getAvailableSpecies));
            this.getReputation = getReputation ?? throw new ArgumentNullException(nameof(getReputation));
        }

        public IReadOnlyList<Order> OpenOrders => open;

        public event Action<Order> OrderPosted;

        /// <summary>Raised after a delivery that leaves the order still open.</summary>
        public event Action<Order> OrderProgressed;

        /// <summary>Raised after the last plant of an order is delivered; the order has left the board.</summary>
        public event Action<Order> OrderFilled;

        /// <summary>Raised when an order runs out of time; it has left the board.</summary>
        public event Action<Order> OrderExpired;

        public void Advance(double simSeconds)
        {
            if (simSeconds <= 0)
                return;

            // Backwards so removing an expired order doesn't skip the next one.
            for (var i = open.Count - 1; i >= 0; i--)
            {
                var order = open[i];
                order.SecondsRemaining = Math.Max(0, order.SecondsRemaining - simSeconds);
                if (order.SecondsRemaining > 0)
                    continue;

                open.RemoveAt(i);
                OrderExpired?.Invoke(order);
            }

            // The timer only runs while there is room, so a freed slot waits a full interval rather than refilling instantly
            // after a long stretch with a full board.
            if (open.Count >= settings.MaxOpenOrders)
                return;

            secondsUntilNextOrder -= simSeconds;
            if (secondsUntilNextOrder > 0)
                return;

            PostOrder();
            secondsUntilNextOrder = settings.SecondsBetweenNewOrders;
        }

        /// <summary>
        /// Gives a harvested plant to the best-paying order that accepts it, breaking ties by the nearest deadline.
        /// </summary>
        /// <returns>The order it went to, or null if no open order wants it.</returns>
        public Order Deliver(ISpeciesDefinition species, int stars)
        {
            Order best = null;
            foreach (var order in open)
            {
                if (!order.Accepts(species, stars))
                    continue;
                if (best == null || order.Reward > best.Reward ||
                    (order.Reward == best.Reward && order.SecondsRemaining < best.SecondsRemaining))
                    best = order;
            }

            if (best == null)
                return null;

            best.Delivered++;
            if (best.IsComplete)
            {
                open.Remove(best);
                OrderFilled?.Invoke(best);
            }
            else
            {
                OrderProgressed?.Invoke(best);
            }

            return best;
        }

        private void PostOrder()
        {
            var species = getAvailableSpecies();
            if (species == null || species.Count == 0)
                return;

            var order = generator.Create(species, getReputation());
            open.Add(order);
            OrderPosted?.Invoke(order);
        }
    }
}
