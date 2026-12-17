using System;

namespace Plantita.Sim.Plants
{
    /// <summary>
    /// Water, light and temperature for one tray or mother plant. The weakest need sets how happy it is,
    /// so plenty of light can't make up for no water.
    /// </summary>
    public sealed class PlantNeeds
    {
        private readonly ISpeciesDefinition species;

        public PlantNeeds(ISpeciesDefinition species)
        {
            this.species = species ?? throw new ArgumentNullException(nameof(species));
            Conditions = GrowingConditions.Ideal(species);
        }

        /// <summary>0 (dry) to 1 (just watered). New plants start watered.</summary>
        public double WaterLevel { get; private set; } = 1;

        public GrowingConditions Conditions { get; set; }

        public double WaterSatisfaction => Clamp01(species.GetWaterSatisfaction(WaterLevel));
        public double LightSatisfaction => Clamp01(species.GetLightSatisfaction(Conditions.Light));
        public double TemperatureSatisfaction => Clamp01(species.Temperature.GetSatisfaction(Conditions.Temperature));

        /// <summary>0 to 1: the weakest of the three needs.</summary>
        public double Satisfaction => Math.Min(WaterSatisfaction, Math.Min(LightSatisfaction, TemperatureSatisfaction));

        /// <summary>Dry enough that thirst is holding growth back, so watering now helps.</summary>
        public bool IsDry => WaterSatisfaction < 1;

        /// <summary>Not dry yet, but will be within this many days at today's drying rate.</summary>
        public bool WillBeDryWithin(double days)
        {
            if (IsDry || species.WaterIntervalDays <= 0)
                return false;

            var levelThen = Math.Max(0, WaterLevel - Conditions.DryingRate * days / species.WaterIntervalDays);
            return species.GetWaterSatisfaction(levelThen) < 1;
        }

        public bool IsTooCold => species.Temperature.IsTooCold(Conditions.Temperature);
        public bool IsTooHot => species.Temperature.IsTooHot(Conditions.Temperature);

        public void Water() => WaterLevel = 1;

        public void Dry(double days)
        {
            if (days <= 0 || species.WaterIntervalDays <= 0)
                return;

            WaterLevel = Math.Max(0, WaterLevel - Conditions.DryingRate * days / species.WaterIntervalDays);
        }

        internal void CopyFrom(PlantNeeds other)
        {
            WaterLevel = other.WaterLevel;
            Conditions = other.Conditions;
        }

        private static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;
    }
}
