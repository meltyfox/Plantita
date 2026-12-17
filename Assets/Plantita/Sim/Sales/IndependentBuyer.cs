using System;
using System.Collections.Generic;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Sales
{
    /// <summary>One species line on the buyer's wish list.</summary>
    public sealed class WishListLine
    {
        internal WishListLine(ISpeciesDefinition species, int quantity, int minStars)
        {
            Species = species;
            Quantity = quantity;
            MinStars = minStars;
        }

        public ISpeciesDefinition Species { get; }
        public int Quantity { get; }
        public int MinStars { get; }
        public int Bought { get; internal set; }

        public int StillWanted => Quantity - Bought;
        public bool IsFilled => Bought >= Quantity;

        public bool Accepts(ISpeciesDefinition species, int stars) => !IsFilled && species == Species && stars >= MinStars;
    }

    /// <summary>
    /// A local garden shop owner who posts a wish list each Monday and buys from it at independent prices,
    /// paying as plants are sold, until the week ends. Seeded so the lists are repeatable.
    /// </summary>
    public sealed class IndependentBuyer
    {
        private readonly List<WishListLine> wishList = new List<WishListLine>();
        private readonly IEconomySettings settings;
        private readonly Random random;

        public IndependentBuyer(IEconomySettings settings, int seed)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            random = new Random(seed);
        }

        public IReadOnlyList<WishListLine> WishList => wishList;

        /// <summary>Raised after a new week's list replaces the old one.</summary>
        public event Action WishListChanged;

        /// <summary>Raised after the last plant on a line is bought.</summary>
        public event Action<WishListLine> LineFilled;

        /// <summary>Replaces the list with a new one drawn from the species the player can grow, each line a different species.</summary>
        public void PostNewWishList(IReadOnlyList<ISpeciesDefinition> availableSpecies)
        {
            wishList.Clear();
            if (availableSpecies != null && availableSpecies.Count > 0)
            {
                var pool = new List<ISpeciesDefinition>(availableSpecies);
                var lines = Math.Min(pool.Count, Math.Max(0, settings.BuyerWishListLines));
                for (var i = 0; i < lines; i++)
                {
                    var pick = random.Next(pool.Count);
                    var species = pool[pick];
                    pool.RemoveAt(pick);

                    var quantity = random.Next(1, Math.Max(1, settings.BuyerMaxPlantsPerLine) + 1);
                    var minStars = random.Next(HarvestQuality.MinStars, HarvestQuality.MaxStars + 1);
                    wishList.Add(new WishListLine(species, quantity, minStars));
                }
            }

            WishListChanged?.Invoke();
        }

        public WishListLine FindLineFor(ISpeciesDefinition species, int stars) =>
            wishList.Find(line => line.Accepts(species, stars));

        public int PricePerPlant(ISpeciesDefinition species, int stars) =>
            Pricing.PricePerPlant(species, stars, SalesChannel.IndependentBuyer, settings);

        /// <summary>Buys up to count plants for the matching line.</summary>
        /// <returns>How many were bought.</returns>
        public int Buy(ISpeciesDefinition species, int stars, int count)
        {
            var line = FindLineFor(species, stars);
            if (line == null || count <= 0)
                return 0;

            var bought = Math.Min(count, line.StillWanted);
            line.Bought += bought;
            if (line.IsFilled)
                LineFilled?.Invoke(line);
            return bought;
        }
    }
}
