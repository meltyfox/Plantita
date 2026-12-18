using System;
using Plantita.Sim.Plants;

namespace Plantita.Game.Hud.PlantStatus
{
    public enum LightFit
    {
        TooLittle,
        JustRight,
        TooMuch,
    }

    /// <summary>
    /// Reads light as four equal bands (shade, dim, indirect, bright) for the plant status lozenges. The species' own
    /// satisfaction curve decides what's right, so the lozenges can never disagree with how the plant actually grows.
    /// </summary>
    public static class LightBands
    {
        public const int Count = 4;

        /// <summary>0 (shade) to 3 (bright) for a light level from 0 to 1.</summary>
        public static int BandOf(double light) => Math.Max(0, Math.Min(Count - 1, (int)(light * Count)));

        /// <summary>The lowest light level that fully satisfies a species, sampled from its curve.</summary>
        public static double LowestFullLight(ISpeciesDefinition species)
        {
            const int steps = 100;
            for (var i = 0; i <= steps; i++)
            {
                var level = (double)i / steps;
                if (species.GetLightSatisfaction(level) >= 1)
                    return level;
            }
            return 1;
        }

        /// <summary>The band the heart sits over: the one holding the lowest fully satisfying light level.</summary>
        public static int PreferredBand(ISpeciesDefinition species) => BandOf(LowestFullLight(species));

        /// <summary>How many lozenges the current light fills: one per band reached, at least one.</summary>
        public static int FilledFor(double light) => BandOf(light) + 1;

        public static LightFit Judge(ISpeciesDefinition species, double light)
        {
            if (species.GetLightSatisfaction(light) >= 1)
                return LightFit.JustRight;
            return light < LowestFullLight(species) ? LightFit.TooLittle : LightFit.TooMuch;
        }
    }
}
