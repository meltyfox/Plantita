using System;
using Plantita.Sim.Timing;

namespace Plantita.Sim.Climate
{
    /// <summary>Today's weather outside the glasshouse: the yearly curves plus a seeded daily variation.</summary>
    public sealed class Weather
    {
        private readonly IClimateSettings settings;
        private readonly Calendar calendar;
        private readonly Random random;

        // -1 to 1, scaled by the live DailyTemperatureVariation so tuning it applies at once.
        private double todaysVariation;

        public Weather(IClimateSettings settings, Calendar calendar, int seed)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
            random = new Random(seed);

            RollTodaysVariation();
            calendar.DayStarted += RollTodaysVariation;
        }

        public double OutsideTemperature =>
            settings.GetOutsideTemperature(calendar.YearFraction) + todaysVariation * settings.DailyTemperatureVariation;

        public double Daylight => Clamp01(settings.GetDaylight(calendar.YearFraction));

        public double DryingRate => Math.Max(0, settings.GetDryingRate(calendar.YearFraction));

        private void RollTodaysVariation() => todaysVariation = random.NextDouble() * 2 - 1;

        private static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;
    }
}
