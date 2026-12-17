namespace Plantita.Sim.Plants
{
    /// <summary>What a bench slot offers a plant right now. Worked out from the weather, the zone and the slot.</summary>
    public readonly struct GrowingConditions
    {
        public GrowingConditions(double light, double temperature, double dryingRate)
        {
            Light = light < 0 ? 0 : light > 1 ? 1 : light;
            Temperature = temperature;
            DryingRate = dryingRate < 0 ? 0 : dryingRate;
        }

        /// <summary>0 (dark) to 1 (full sun).</summary>
        public double Light { get; }

        /// <summary>°C.</summary>
        public double Temperature { get; }

        /// <summary>How fast compost dries compared with the species' authored watering interval.</summary>
        public double DryingRate { get; }

        /// <summary>Full light, comfortable warmth and authored drying: every need met as long as it is watered.</summary>
        public static GrowingConditions Ideal(ISpeciesDefinition species) =>
            new GrowingConditions(1, (species.Temperature.ComfortMin + species.Temperature.ComfortMax) / 2, 1);
    }
}
