using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    /// <summary>
    /// Plain C# stand-in for the ScriptableObject, which is the point of the interface:
    /// the sim is testable without creating Unity assets. Defaults to needs that are always fully met,
    /// so growth tests see pure stage timing; needs tests change the fields they care about.
    /// </summary>
    internal sealed class FakeSpecies : ISpeciesDefinition
    {
        public readonly double[] SecondsPerStage = { 10, 20, 30, 0 };
        public double DrainPerSecond;

        // Linear by default: satisfaction equals the level. Ignored while the matching Always flag is set.
        public bool AlwaysHappyWithWater = true;
        public bool AlwaysHappyWithLight = true;

        public string Name = "Fake";
        public int Seed = 5;
        public int Sell = 10;
        public int Unlock = 50;
        public bool StartsUnlocked = true;

        public string DisplayName => Name;
        public double GetSecondsInStage(GrowthStage stage) => SecondsPerStage[(int)stage];
        public double WaterDrainPerSecond => DrainPerSecond;
        public double GetWaterSatisfaction(double waterLevel) => AlwaysHappyWithWater ? 1 : waterLevel;
        public double GetLightSatisfaction(double lightLevel) => AlwaysHappyWithLight ? 1 : lightLevel;
        public int SeedCost => Seed;
        public int SellPrice => Sell;
        public int UnlockCost => Unlock;
        public bool UnlockedAtStart => StartsUnlocked;
    }
}
