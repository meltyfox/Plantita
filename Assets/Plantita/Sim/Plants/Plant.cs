using System;

namespace Plantita.Sim.Plants
{
    /// <summary>One growing plant. Advances through stages purely on elapsed sim time (needs arrive in M2).</summary>
    public sealed class Plant
    {
        public Plant(ISpeciesDefinition species)
        {
            Species = species ?? throw new ArgumentNullException(nameof(species));
        }

        public ISpeciesDefinition Species { get; }
        public GrowthStage Stage { get; private set; } = GrowthStage.Seed;
        public double SecondsInStage { get; private set; }
        public bool IsFullyGrown => Stage == GrowthStages.Final;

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

        /// <summary>Advances growth by one sim step. Moves at most one stage per call so every stage is observable.</summary>
        public void Grow(double simSeconds)
        {
            if (IsFullyGrown || simSeconds <= 0)
                return;

            SecondsInStage += simSeconds;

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
    }
}
