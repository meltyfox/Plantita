namespace Plantita.Sim.Plants
{
    /// <summary>
    /// Tuning data for one species, as the sim sees it. The Unity layer implements this on a
    /// ScriptableObject; the sim reads through the interface on every tick, so Inspector edits
    /// made during Play take effect immediately.
    /// </summary>
    public interface ISpeciesDefinition
    {
        string DisplayName { get; }

        /// <summary>Sim seconds a plant spends in this stage before advancing, when all needs are met. Ignored for the final stage.</summary>
        double GetSecondsInStage(GrowthStage stage);

        /// <summary>Fraction of a full water reservoir (0 to 1) used per sim second.</summary>
        double WaterDrainPerSecond { get; }

        /// <summary>How happy the plant is (0 to 1) at a water level from 0 (dry) to 1 (just watered).</summary>
        double GetWaterSatisfaction(double waterLevel);

        /// <summary>How happy the plant is (0 to 1) at a light level from 0 (dark) to 1 (full sun).</summary>
        double GetLightSatisfaction(double lightLevel);

        /// <summary>Money paid each time one is planted.</summary>
        int SeedCost { get; }

        /// <summary>What a one-star harvest sells for when no order wants it. Order rewards are built from this too.</summary>
        int SellPrice { get; }

        /// <summary>One-off shop price to start growing this species. Ignored when UnlockedAtStart.</summary>
        int UnlockCost { get; }

        bool UnlockedAtStart { get; }
    }
}
