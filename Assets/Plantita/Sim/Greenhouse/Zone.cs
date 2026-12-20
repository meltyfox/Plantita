using System;

namespace Plantita.Sim.Greenhouse
{
    /// <summary>
    /// A part of the glasshouse with its own heating. Sun through the glass warms it above the outside temperature,
    /// and heating holds it at or above the heat target.
    /// </summary>
    public sealed class Zone
    {
        private double solarGainAtFullSun;

        public Zone(string name, double? heatTarget, double solarGainAtFullSun)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            HeatTarget = heatTarget;
            SolarGainAtFullSun = solarGainAtFullSun;
        }

        public string Name { get; }

        /// <summary>°C the heating keeps the zone at or above. Null leaves it unheated.</summary>
        public double? HeatTarget { get; set; }

        /// <summary>°C the glass adds over the outside temperature at full daylight.</summary>
        public double SolarGainAtFullSun
        {
            get => solarGainAtFullSun;
            set => solarGainAtFullSun = Math.Max(0, value);
        }

        /// <summary>°C the zone would be with the heating off: outside plus the sun through the glass.</summary>
        public double GetUnheatedTemperature(double outsideTemperature, double daylight) =>
            outsideTemperature + SolarGainAtFullSun * daylight;

        public double GetTemperature(double outsideTemperature, double daylight)
        {
            var unheated = GetUnheatedTemperature(outsideTemperature, daylight);
            return HeatTarget.HasValue ? Math.Max(unheated, HeatTarget.Value) : unheated;
        }

        /// <summary>°C the heating is adding above the unheated temperature: zero when off or when the sun is enough.</summary>
        public double HeatingDegrees(double outsideTemperature, double daylight) =>
            HeatTarget.HasValue ? Math.Max(0, HeatTarget.Value - GetUnheatedTemperature(outsideTemperature, daylight)) : 0;
    }
}
