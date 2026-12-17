using System;
using Plantita.Sim.Climate;

namespace Plantita.Tests.EditMode
{
    /// <summary>Flat weather by default, so growth tests aren't affected by the time of year.</summary>
    internal sealed class FakeClimateSettings : IClimateSettings
    {
        public Func<double, double> Temperature = _ => 20;
        public Func<double, double> Daylight = _ => 1;
        public Func<double, double> Drying = _ => 1;
        public double Variation;
        public double SolarGain;

        public double GetOutsideTemperature(double yearFraction) => Temperature(yearFraction);
        public double GetDaylight(double yearFraction) => Daylight(yearFraction);
        public double GetDryingRate(double yearFraction) => Drying(yearFraction);
        public double DailyTemperatureVariation => Variation;
        public double SolarGainAtFullSun => SolarGain;
    }
}
