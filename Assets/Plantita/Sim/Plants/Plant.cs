using System;

namespace Plantita.Sim.Plants
{
    /// <summary>
    /// One growing plant. Growth speed each tick is scaled by how well its water and light needs are met,
    /// and the time-weighted average of that score becomes its harvest quality.
    /// </summary>
    public sealed class Plant
    {
        private double lightLevel = 1;

        // Time-weighted satisfaction while growing. Kept as a sum rather than a running average so
        // ticks of any length weigh correctly and there is no rounding drift over a long grow.
        private double satisfactionSecondsWhileGrowing;
        private double secondsSpentGrowing;

        public Plant(ISpeciesDefinition species)
        {
            Species = species ?? throw new ArgumentNullException(nameof(species));
        }

        public ISpeciesDefinition Species { get; }
        public GrowthStage Stage { get; private set; } = GrowthStage.Seed;

        /// <summary>Growth progress in the current stage, in sim seconds at full satisfaction.</summary>
        public double SecondsInStage { get; private set; }

        public bool IsFullyGrown => Stage == GrowthStages.Final;

        /// <summary>0 (dry) to 1 (just watered). New plants start watered.</summary>
        public double WaterLevel { get; private set; } = 1;

        /// <summary>0 (dark) to 1 (full sun). Set by whatever the plant sits in, such as a greenhouse plot.</summary>
        public double LightLevel
        {
            get => lightLevel;
            set => lightLevel = Clamp01(value);
        }

        /// <summary>
        /// 0 to 1: how well needs are met right now. The weakest need sets it, so plenty of light
        /// can't make up for no water.
        /// </summary>
        public double Satisfaction =>
            Math.Min(
                Clamp01(Species.GetWaterSatisfaction(WaterLevel)),
                Clamp01(Species.GetLightSatisfaction(LightLevel)));

        /// <summary>Time-weighted Satisfaction from planting until fully grown. 1 before any growth has happened.</summary>
        public double AverageSatisfaction =>
            secondsSpentGrowing > 0 ? satisfactionSecondsWhileGrowing / secondsSpentGrowing : 1;

        public int QualityStars => HarvestQuality.StarsFor(AverageSatisfaction);

        /// <summary>0 to 1 through the current stage; 1 once fully grown.</summary>
        public double StageProgress
        {
            get
            {
                if (IsFullyGrown)
                    return 1;

                var stageLength = Species.GetSecondsInStage(Stage);
                return stageLength <= 0 ? 1 : Math.Min(1, SecondsInStage / stageLength);
            }
        }

        /// <summary>Raised after Stage changes. The argument is the plant, so one handler can serve many plants.</summary>
        public event Action<Plant> StageChanged;

        public void Water() => WaterLevel = 1;

        /// <summary>Advances needs and growth by one sim step. Moves at most one stage per call so every stage is observable.</summary>
        public void Grow(double simSeconds)
        {
            if (simSeconds <= 0)
                return;

            // Satisfaction is sampled before draining so a freshly watered plant gets full credit for the tick it was watered in.
            var satisfaction = Satisfaction;
            WaterLevel = Math.Max(0, WaterLevel - Math.Max(0, Species.WaterDrainPerSecond) * simSeconds);

            if (IsFullyGrown)
                return;

            satisfactionSecondsWhileGrowing += satisfaction * simSeconds;
            secondsSpentGrowing += simSeconds;
            SecondsInStage += satisfaction * simSeconds;

            var stageLength = Species.GetSecondsInStage(Stage);
            if (SecondsInStage < stageLength)
                return;

            // Carry the overshoot so stage lengths that aren't a whole number of ticks don't drift.
            // Clamped at zero for when a live edit shortens the stage below time already spent.
            SecondsInStage = Math.Max(0, SecondsInStage - Math.Max(0, stageLength));
            Stage++;

            if (IsFullyGrown)
                SecondsInStage = 0;

            StageChanged?.Invoke(this);
        }

        private static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;
    }
}
