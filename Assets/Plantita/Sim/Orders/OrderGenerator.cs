using System;
using System.Collections.Generic;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Orders
{
    /// <summary>
    /// Makes new orders from the species the player can grow. Seeded, so a given seed and sequence of calls
    /// always produces the same orders: tests can pin exact orders, and a save (M4) can resume the same stream.
    /// </summary>
    public sealed class OrderGenerator
    {
        private readonly Random random;
        private readonly IEconomySettings settings;
        private int nextId = 1;

        public OrderGenerator(IEconomySettings settings, int seed)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            random = new Random(seed);
        }

        /// <summary>Most plants an order may ask for at this reputation.</summary>
        public int MaxQuantityFor(int reputation)
        {
            var extra = settings.ReputationPerExtraOrderQuantity > 0 ? reputation / settings.ReputationPerExtraOrderQuantity : 0;
            return Math.Max(1, settings.BaseMaxOrderQuantity + extra);
        }

        public Order Create(IReadOnlyList<ISpeciesDefinition> availableSpecies, int reputation)
        {
            if (availableSpecies == null || availableSpecies.Count == 0)
                throw new ArgumentException("Need at least one species to order.", nameof(availableSpecies));

            var species = availableSpecies[random.Next(availableSpecies.Count)];
            var quantity = random.Next(1, MaxQuantityFor(reputation) + 1);
            var minStars = random.Next(HarvestQuality.MinStars, HarvestQuality.MaxStars + 1);
            var reward = Pricing.OrderReward(species, quantity, minStars, settings);
            var deadline = species.SecondsToFullyGrown() * settings.OrderDeadlineGrowTimeMultiplier + settings.OrderDeadlinePaddingSeconds;

            return new Order(nextId++, species, quantity, minStars, reward, Math.Max(1, deadline));
        }
    }
}
