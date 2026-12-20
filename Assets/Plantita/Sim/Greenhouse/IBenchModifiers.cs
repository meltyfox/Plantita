namespace Plantita.Sim.Greenhouse
{
    /// <summary>
    /// Equipment that changes the conditions on the benches, such as insulation, heat mats, grow lights, vents and
    /// irrigation. An interface so the glasshouse needn't know about upgrades, and a glasshouse without one grows plants
    /// under the plain weather.
    /// </summary>
    public interface IBenchModifiers
    {
        /// <summary>Light on this slot after shading or grow lights, from the daylight that reaches it.</summary>
        double AdjustLight(BenchSlot slot, double light);

        /// <summary>°C on this slot after heat mats or vents, from its zone's temperature.</summary>
        double AdjustTemperature(BenchSlot slot, double temperature);

        double AdjustDrying(BenchSlot slot, double dryingRate);

        /// <summary>Whether whatever is in this slot gets watered as soon as it's thirsty.</summary>
        bool AutoWaters(BenchSlot slot);
    }
}
