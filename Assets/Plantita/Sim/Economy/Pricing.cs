using System;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// The money formulas in one place, so orders, the supplier and the bench can't drift apart. All in pence. Every price
    /// the player pays or is paid is whole pounds; only per-plant rates underneath keep their pence.
    /// </summary>
    public static class Pricing
    {
        private const int PenceInAPound = 100;

        public static int PricePerPlant(ISpeciesDefinition species, int stars, SalesChannel channel, IEconomySettings settings) =>
            RoundMoney(species.BasePrice * settings.GetQualityPriceMultiplier(stars) * settings.GetChannelPriceMultiplier(channel));

        /// <summary>What an order pays: the rate for plants at its minimum quality, for all of them, in whole pounds.</summary>
        public static int OrderPrice(ISpeciesDefinition species, int quantity, int minStars, SalesChannel channel, IEconomySettings settings) =>
            RoundToPounds(quantity * species.BasePrice * settings.GetQualityPriceMultiplier(minStars) * settings.GetChannelPriceMultiplier(channel));

        /// <param name="plugPriceMultiplier">Multiplies the price of plugs, for a discount.</param>
        public static int TrayStockCost(ISpeciesDefinition species, PropagationSource source, int count, double plugPriceMultiplier = 1) => source switch
        {
            PropagationSource.Plug => RoundToPounds(species.PlugPrice * count * Math.Max(0, plugPriceMultiplier)),
            PropagationSource.Seed => RoundToPounds(species.SeedTrayPrice),
            _ => 0,
        };

        public static int MotherPlantCost(ISpeciesDefinition species) => RoundToPounds(species.MotherPlantPrice);

        public static int PottingOnCost(ISpeciesDefinition species, int count) => RoundToPounds(species.PottingOnCostPerPlant * count);

        // Away from zero so a cheap plant with a small multiplier still earns at least what it rounds to, not one less.
        public static int RoundMoney(double amount) => (int)Math.Round(amount, MidpointRounding.AwayFromZero);

        /// <summary>
        /// Rounds pence to the nearest whole pound. Anything above nothing costs at least £1, so cheap stock never
        /// rounds down to free.
        /// </summary>
        public static int RoundToPounds(double pence)
        {
            if (pence <= 0)
                return 0;
            var pounds = Math.Round(pence / PenceInAPound, MidpointRounding.AwayFromZero);
            return (int)Math.Max(1, pounds) * PenceInAPound;
        }
    }
}
