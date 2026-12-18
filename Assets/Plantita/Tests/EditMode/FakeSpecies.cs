using System.Collections.Generic;
using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    /// <summary>
    /// Plain C# stand-in for the ScriptableObject, which is the point of the interface: the sim is testable without
    /// Unity assets. Defaults to needs that are always met, so growth tests see pure stage timing, and round numbers
    /// so expectations can be worked out by hand. Needs tests change the fields they care about.
    /// </summary>
    internal sealed class FakeSpecies : ISpeciesDefinition
    {
        public readonly double[] DaysPerStage = { 10, 20, 30, 0 };
        public readonly int[] PlantsPerSlot = { 24, 12, 6, 6 };
        public readonly HashSet<PropagationSource> Sources =
            new HashSet<PropagationSource> { PropagationSource.Plug, PropagationSource.Seed, PropagationSource.Cutting };

        public string Name = "Fake";
        public int SpeciesTier = 1;
        public double Germination = 5;
        public double MinGermination = 1;
        public double WaterInterval = 10;

        // Linear by default: satisfaction equals the level. Ignored while the matching Always flag is set.
        public bool AlwaysHappyWithWater = true;

        /// <summary>With AlwaysHappyWithWater off, satisfaction rises linearly to 1 at this water level.</summary>
        public double WaterLevelForFullSatisfaction = 1;
        public bool AlwaysHappyWithLight = true;

        /// <summary>With AlwaysHappyWithLight off, satisfaction at a light level; linear when null.</summary>
        public System.Func<double, double> LightCurve;
        public TemperatureRange TemperatureRange = new TemperatureRange(0, 10, 30, 40);

        public int Base = 100;
        public int Plug = 20;
        public int SeedTray = 50;
        public int Mother = 500;
        public int PottingOn = 10;
        public int CuttingsPerSet = 30;
        public double CuttingDays = 14;

        public string DisplayName => Name;
        public int Tier => SpeciesTier;
        public bool CanPropagateFrom(PropagationSource source) => Sources.Contains(source);
        public double GetDaysInStage(GrowthStage stage) => DaysPerStage[(int)stage];
        public double GerminationDays => Germination;
        public double MinGerminationRate => MinGermination;
        public int GetPlantsPerSlot(GrowthStage stage) => PlantsPerSlot[(int)stage];
        public double WaterIntervalDays => WaterInterval;
        public double GetWaterSatisfaction(double waterLevel) => AlwaysHappyWithWater ? 1 : System.Math.Min(1, waterLevel / WaterLevelForFullSatisfaction);
        public double GetLightSatisfaction(double lightLevel) => AlwaysHappyWithLight ? 1 : LightCurve?.Invoke(lightLevel) ?? lightLevel;
        public TemperatureRange Temperature => TemperatureRange;
        public int BasePrice => Base;
        public int PlugPrice => Plug;
        public int SeedTrayPrice => SeedTray;
        public int MotherPlantPrice => Mother;
        public int PottingOnCostPerPlant => PottingOn;
        public int CuttingsPerHarvest => CuttingsPerSet;
        public double DaysBetweenCuttings => CuttingDays;
    }
}
