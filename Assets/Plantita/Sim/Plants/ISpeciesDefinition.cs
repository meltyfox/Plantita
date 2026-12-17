namespace Plantita.Sim.Plants
{
    /// <summary>
    /// Tuning data for one species, as the sim sees it. The Unity layer implements this on a ScriptableObject;
    /// the sim reads through the interface on every tick, so Inspector edits made during Play take effect immediately.
    /// Times are in game days and money in pence.
    /// </summary>
    public interface ISpeciesDefinition
    {
        string DisplayName { get; }

        /// <summary>The nursery tier (1 to 4) at which the supplier starts selling this species.</summary>
        int Tier { get; }

        bool CanPropagateFrom(PropagationSource source);

        /// <summary>Days a tray spends growing in this stage with every need met. Ignored for Overgrown.</summary>
        double GetDaysInStage(GrowthStage stage);

        /// <summary>Extra Propagating days when started from seed.</summary>
        double GerminationDays { get; }

        /// <summary>The worst fraction (0 to 1) of a seed tray that comes up. Each tray rolls between this and 1.</summary>
        double MinGerminationRate { get; }

        /// <summary>Plants that fit in one bench slot at this stage. Bigger pots fit fewer.</summary>
        int GetPlantsPerSlot(GrowthStage stage);

        /// <summary>Days from just watered to bone dry, at a drying rate of 1.</summary>
        double WaterIntervalDays { get; }

        /// <summary>How happy the plant is (0 to 1) at a water level from 0 (dry) to 1 (just watered).</summary>
        double GetWaterSatisfaction(double waterLevel);

        /// <summary>How happy the plant is (0 to 1) at a light level from 0 (dark) to 1 (full sun).</summary>
        double GetLightSatisfaction(double lightLevel);

        TemperatureRange Temperature { get; }

        /// <summary>Supermarket price in pence for one 1-star finished plant. Every channel's price is built from this.</summary>
        int BasePrice { get; }

        /// <summary>Pence per plug.</summary>
        int PlugPrice { get; }

        /// <summary>Pence for enough seed to sow one tray.</summary>
        int SeedTrayPrice { get; }

        /// <summary>Pence for one mother plant, which then gives free cuttings.</summary>
        int MotherPlantPrice { get; }

        /// <summary>Pence for the pot and compost each liner needs when potted on.</summary>
        int PottingOnCostPerPlant { get; }

        /// <summary>Cuttings a healthy mother plant offers each time it is ready.</summary>
        int CuttingsPerHarvest { get; }

        /// <summary>Days with every need met for a mother plant to grow a new set of cuttings.</summary>
        double DaysBetweenCuttings { get; }
    }
}
