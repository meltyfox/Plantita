using System;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;

namespace Plantita.Sim.Economy
{
    /// <summary>The money formulas in one place, so channels, contracts and the supplier can't drift apart. All in pence.</summary>
    public static class Pricing
    {
        public static int PricePerPlant(ISpeciesDefinition species, int stars, SalesChannel channel, IEconomySettings settings) =>
            RoundMoney(species.BasePrice * settings.GetQualityPriceMultiplier(stars) * settings.GetChannelPriceMultiplier(channel));

        public static int TrayStockCost(ISpeciesDefinition species, PropagationSource source, int count) => source switch
        {
            PropagationSource.Plug => species.PlugPrice * count,
            PropagationSource.Seed => species.SeedTrayPrice,
            _ => 0,
        };

        public static int PottingOnCost(ISpeciesDefinition species, int count) => species.PottingOnCostPerPlant * count;

        // Away from zero so a cheap plant with a small multiplier still earns at least what it rounds to, not one less.
        public static int RoundMoney(double amount) => (int)Math.Round(amount, MidpointRounding.AwayFromZero);
    }
}
