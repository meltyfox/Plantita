using System;
using System.Collections.Generic;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Sales
{
    /// <summary>
    /// Makes contract offers from the species the player can grow. Seeded, so a given seed and sequence of calls
    /// always gives the same offers: tests can pin exact contracts and a save can resume the same stream.
    /// </summary>
    public sealed class ContractGenerator
    {
        private readonly Random random;
        private readonly IEconomySettings settings;
        private int nextId = 1;

        public ContractGenerator(IEconomySettings settings, int seed)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            random = new Random(seed);
        }

        /// <summary>Most plants per delivery a contract may ask for at this reputation.</summary>
        public int MaxPlantsPerDeliveryFor(int reputation) =>
            Math.Max(1, settings.BaseContractPlantsPerDelivery + (int)(reputation * Math.Max(0, settings.ContractPlantsPerReputation)));

        public Contract Create(IReadOnlyList<ISpeciesDefinition> availableSpecies, int reputation)
        {
            if (availableSpecies == null || availableSpecies.Count == 0)
                throw new ArgumentException("Need at least one species to contract for.", nameof(availableSpecies));

            var species = availableSpecies[random.Next(availableSpecies.Count)];
            var max = MaxPlantsPerDeliveryFor(reputation);
            var plants = random.Next(Math.Max(1, max / 2), max + 1);
            var minStars = random.Next(HarvestQuality.MinStars, HarvestQuality.MaxStars + 1);
            var minDeliveries = Math.Max(1, settings.MinContractDeliveries);
            var deliveries = random.Next(minDeliveries, Math.Max(minDeliveries, settings.MaxContractDeliveries) + 1);
            var price = Pricing.PricePerPlant(species, minStars, SalesChannel.Supermarket, settings);

            return new Contract(nextId++, species, plants, minStars, price,
                Math.Max(1, settings.ContractDeliveryIntervalDays), deliveries, settings.ContractOfferLifetimeDays);
        }
    }
}
