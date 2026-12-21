using System;

namespace Plantita.Sim.Plants
{
    /// <summary>
    /// A batch of one species filling one bench slot: the sim's growing unit. Growth speed each day is scaled by how
    /// well its needs are met, and the time-weighted average of that while growing becomes its quality.
    /// </summary>
    public sealed class Tray
    {
        private readonly IGrowthSettings growthSettings;

        // Time-weighted satisfaction while growing. Kept as a sum rather than a running average so steps of any
        // length weigh correctly and there is no rounding drift over a long grow.
        private double satisfactionDaysWhileGrowing;
        private double daysSpentGrowing;

        // Seed that never comes up; only known once propagation ends.
        private int seedThatFailsToGerminate;

        /// <param name="seedThatFailsToGerminate">For seed trays: how many of count are lost when propagation ends.</param>
        public Tray(ISpeciesDefinition species, PropagationSource source, int count, IGrowthSettings growthSettings,
            int seedThatFailsToGerminate = 0)
        {
            if (count < 1)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (seedThatFailsToGerminate < 0 || seedThatFailsToGerminate >= count)
                throw new ArgumentOutOfRangeException(nameof(seedThatFailsToGerminate), "At least one seed must come up.");

            Species = species ?? throw new ArgumentNullException(nameof(species));
            this.growthSettings = growthSettings ?? throw new ArgumentNullException(nameof(growthSettings));
            Source = source;
            Count = count;
            this.seedThatFailsToGerminate = seedThatFailsToGerminate;
            Stage = source == PropagationSource.Plug ? GrowthStage.Liner : GrowthStage.Propagating;
            Needs = new PlantNeeds(species);
        }

        public ISpeciesDefinition Species { get; }
        public PropagationSource Source { get; }
        public int Count { get; private set; }
        public GrowthStage Stage { get; private set; }
        public PlantNeeds Needs { get; }

        /// <summary>Growth in the current stage, in days at full satisfaction.</summary>
        public double DaysInStage { get; private set; }

        /// <summary>Days this stage takes with every need met, after the global grow-time scale.</summary>
        public double StageLengthDays
        {
            get
            {
                var days = Species.GetDaysInStage(Stage);
                if (Stage == GrowthStage.Propagating && Source == PropagationSource.Seed)
                    days += Species.GerminationDays;
                return Math.Max(0, days * growthSettings.GrowthTimeScale);
            }
        }

        /// <summary>0 to 1 through the current stage.</summary>
        public double StageProgress
        {
            get
            {
                if (Stage == GrowthStage.Overgrown)
                    return 1;

                var length = StageLengthDays;
                return length <= 0 ? 1 : Math.Min(1, DaysInStage / length);
            }
        }

        public bool IsReadyToPotOn => Stage == GrowthStage.Liner && StageProgress >= 1;
        public bool IsReadyToSell => Stage >= GrowthStage.Finished && StageProgress >= 1;
        public bool IsGrowing => !IsReadyToPotOn && !IsReadyToSell;

        /// <summary>Time-weighted satisfaction while growing. 1 before any growth has happened.</summary>
        public double AverageSatisfaction => daysSpentGrowing > 0 ? satisfactionDaysWhileGrowing / daysSpentGrowing : 1;

        public int QualityStars => Math.Max(HarvestQuality.MinStars, HarvestQuality.StarsFor(AverageSatisfaction) - StarsLostToAge);

        /// <summary>Days since the tray became ready to sell.</summary>
        public double DaysReady { get; private set; }

        /// <summary>Stars an overgrown tray has lost to age.</summary>
        public int StarsLostToAge
        {
            get
            {
                var perStar = growthSettings.OvergrownDaysPerStarLost;
                if (Stage != GrowthStage.Overgrown || perStar <= 0)
                    return 0;
                return (int)(Math.Max(0, DaysReady - growthSettings.PrimeDays) / perStar);
            }
        }

        /// <summary>Days left before a ready tray becomes overgrown; zero once it is.</summary>
        public double PrimeDaysLeft => Stage == GrowthStage.Finished ? Math.Max(0, growthSettings.PrimeDays - DaysReady) : 0;

        /// <summary>Raised after Stage changes. The argument is the tray, so one handler can serve many trays.</summary>
        public event Action<Tray> StageChanged;

        /// <summary>Raised after Count changes for any reason: germination, potting on or a sale.</summary>
        public event Action<Tray> CountChanged;

        public void Water() => Needs.Water();

        /// <summary>Advances needs and growth. Moves at most one stage per call so every stage is observable.</summary>
        public void Grow(double days)
        {
            if (days <= 0)
                return;

            // Sampled before drying so a freshly watered tray gets full credit for the step it was watered in.
            var satisfaction = Needs.Satisfaction;
            Needs.Dry(days);

            if (IsReadyToSell)
            {
                Age(days);
                return;
            }

            if (!IsGrowing)
                return;

            satisfactionDaysWhileGrowing += satisfaction * days;
            daysSpentGrowing += days;
            DaysInStage += satisfaction * days;

            var length = StageLengthDays;
            if (DaysInStage < length)
                return;

            if (Stage != GrowthStage.Propagating)
            {
                // Liners wait to be potted on and finished trays wait to be sold, so hold progress at the end.
                DaysInStage = length;
                return;
            }

            // Carry the overshoot so stage lengths that aren't a whole number of steps don't drift.
            DaysInStage -= length;
            Stage = GrowthStage.Liner;
            StageChanged?.Invoke(this);

            if (seedThatFailsToGerminate > 0)
            {
                Count -= seedThatFailsToGerminate;
                seedThatFailsToGerminate = 0;
                CountChanged?.Invoke(this);
            }
        }

        /// <summary>
        /// A tray of young or finished plants that grew somewhere else, at the start of stage. pastSatisfaction (0 to 1)
        /// is how well they were looked after before, counted as one stage of history, so neglected plants start at
        /// low stars and good care from here brings them up.
        /// </summary>
        internal static Tray Grown(ISpeciesDefinition species, GrowthStage stage, int count, IGrowthSettings growthSettings,
            double pastSatisfaction)
        {
            if (stage != GrowthStage.Liner && stage != GrowthStage.Finished)
                throw new ArgumentOutOfRangeException(nameof(stage), stage, "Grown trays arrive as liners or finished plants.");

            var tray = new Tray(species, PropagationSource.Plug, count, growthSettings) { Stage = stage };
            var pastDays = Math.Max(1, species.GetDaysInStage(stage - 1) * growthSettings.GrowthTimeScale);
            tray.daysSpentGrowing = pastDays;
            tray.satisfactionDaysWhileGrowing = pastDays * Math.Max(0, Math.Min(1, pastSatisfaction));
            return tray;
        }

        /// <summary>Ages a ready tray kept off the benches, where it doesn't grow or dry out.</summary>
        internal void AgeOffBench(double days)
        {
            if (days > 0 && IsReadyToSell)
                Age(days);
        }

        /// <summary>A ready tray stays prime for a while, then becomes overgrown and slowly loses stars.</summary>
        private void Age(double days)
        {
            DaysReady += days;
            if (Stage != GrowthStage.Finished || DaysReady < growthSettings.PrimeDays)
                return;

            Stage = GrowthStage.Overgrown;
            StageChanged?.Invoke(this);
        }

        /// <summary>Moves a ready liner tray into sale pots, keeping finishedCount plants in this slot.</summary>
        internal void PotOn(int finishedCount)
        {
            if (!IsReadyToPotOn)
                throw new InvalidOperationException("Only a ready liner tray can be potted on.");
            if (finishedCount < 1 || finishedCount > Count)
                throw new ArgumentOutOfRangeException(nameof(finishedCount));

            Stage = GrowthStage.Finished;
            DaysInStage = 0;
            StageChanged?.Invoke(this);
            SetCount(finishedCount);
        }

        /// <summary>A new tray of count plants with the same history, for overflow when potting on. Count leaves this tray.</summary>
        internal Tray SplitOff(int count)
        {
            if (count < 1 || count >= Count)
                throw new ArgumentOutOfRangeException(nameof(count));

            var split = new Tray(Species, Source, count, growthSettings)
            {
                Stage = Stage,
                DaysInStage = DaysInStage,
                DaysReady = DaysReady,
                satisfactionDaysWhileGrowing = satisfactionDaysWhileGrowing,
                daysSpentGrowing = daysSpentGrowing,
            };
            split.Needs.CopyFrom(Needs);
            SetCount(Count - count);
            return split;
        }

        /// <summary>Takes plants out for sale. A tray at zero is empty and its slot should clear it.</summary>
        internal void RemovePlants(int count)
        {
            if (count < 1 || count > Count)
                throw new ArgumentOutOfRangeException(nameof(count));

            SetCount(Count - count);
        }

        private void SetCount(int count)
        {
            if (count == Count)
                return;

            Count = count;
            CountChanged?.Invoke(this);
        }
    }
}
