namespace Plantita.Sim.Climate
{
    /// <summary>
    /// Yearly weather curves. Seasons affect growth only through these conditions, never through a season multiplier,
    /// so heating, shading and grow lights always matter. Implemented by a ScriptableObject and read live.
    /// </summary>
    public interface IClimateSettings
    {
        /// <summary>Outside temperature in °C at a point in the year (0 = first dawn of spring, 1 = end of winter).</summary>
        double GetOutsideTemperature(double yearFraction);

        /// <summary>Daylight reaching an unshaded bench, 0 (dark) to 1 (full summer sun).</summary>
        double GetDaylight(double yearFraction);

        /// <summary>How fast compost dries compared with the species' authored watering interval. 1 = as authored.</summary>
        double GetDryingRate(double yearFraction);

        /// <summary>Each day's temperature varies from the curve by up to this many °C either way.</summary>
        double DailyTemperatureVariation { get; }

        /// <summary>°C the glass adds over the outside temperature at full daylight, before any heating.</summary>
        double SolarGainAtFullSun { get; }
    }
}
