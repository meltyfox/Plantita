using System;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Economy
{
    /// <summary>The money formulas in one place, so the shop, orders and loose sales can't drift apart.</summary>
    public static class Pricing
    {
        public static int SellPrice(ISpeciesDefinition species, int stars, IEconomySettings settings) =>
            RoundMoney(species.SellPrice * settings.GetQualityPriceMultiplier(stars));

        public static int OrderReward(ISpeciesDefinition species, int quantity, int minStars, IEconomySettings settings) =>
            RoundMoney(species.SellPrice * quantity * settings.GetQualityPriceMultiplier(minStars) * settings.OrderRewardMultiplier);

        // Away from zero so a cheap plant with a small multiplier still earns at least what it rounds to, not one less.
        private static int RoundMoney(double amount) => (int)Math.Round(amount, MidpointRounding.AwayFromZero);
    }
}
