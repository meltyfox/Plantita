using System;

namespace Plantita.Sim.Plants
{
    /// <summary>
    /// How a species responds to temperature in °C: fully happy between ComfortMin and ComfortMax, falling linearly
    /// to nothing at Chill below and HeatLimit above. Four numbers rather than a curve so the HUD can say
    /// "too cold" or "too hot" and the species editor can show the range as text.
    /// </summary>
    public readonly struct TemperatureRange
    {
        public TemperatureRange(double chill, double comfortMin, double comfortMax, double heatLimit)
        {
            if (!(chill <= comfortMin && comfortMin <= comfortMax && comfortMax <= heatLimit))
                throw new ArgumentException("Expected chill <= comfortMin <= comfortMax <= heatLimit.");

            Chill = chill;
            ComfortMin = comfortMin;
            ComfortMax = comfortMax;
            HeatLimit = heatLimit;
        }

        public double Chill { get; }
        public double ComfortMin { get; }
        public double ComfortMax { get; }
        public double HeatLimit { get; }

        public bool IsTooCold(double temperature) => temperature < ComfortMin;

        public bool IsTooHot(double temperature) => temperature > ComfortMax;

        /// <summary>0 to 1.</summary>
        public double GetSatisfaction(double temperature)
        {
            if (temperature < ComfortMin)
                return Ramp(temperature, Chill, ComfortMin);
            if (temperature > ComfortMax)
                return Ramp(temperature, HeatLimit, ComfortMax);
            return 1;
        }

        // Linear from 0 at zeroAt to 1 at oneAt. A zero-width ramp is a hard edge.
        private static double Ramp(double value, double zeroAt, double oneAt)
        {
            if (zeroAt == oneAt)
                return 0;

            var t = (value - zeroAt) / (oneAt - zeroAt);
            return t < 0 ? 0 : t > 1 ? 1 : t;
        }
    }
}
