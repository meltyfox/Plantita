using System;

namespace Plantita.Sim.Plants
{
    /// <summary>
    /// Stock plant kept on a bench for free cuttings. It grows a set of cuttings, holds them for a while, then they
    /// get leggy and are lost a few at a time. Taking cuttings starts the next set growing.
    /// </summary>
    public sealed class MotherPlant
    {
        private readonly IGrowthSettings growthSettings;
        private double leggyLoss;

        public MotherPlant(ISpeciesDefinition species, IGrowthSettings growthSettings)
        {
            Species = species ?? throw new ArgumentNullException(nameof(species));
            this.growthSettings = growthSettings ?? throw new ArgumentNullException(nameof(growthSettings));
            Needs = new PlantNeeds(species);
        }

        public ISpeciesDefinition Species { get; }
        public PlantNeeds Needs { get; }

        /// <summary>Cuttings ready to take now.</summary>
        public int CuttingsReady { get; private set; }

        public bool HasCuttingsReady => CuttingsReady > 0;

        /// <summary>Growth towards the next set of cuttings, in days at full satisfaction. Paused while cuttings are held.</summary>
        public double DaysGrowingCuttings { get; private set; }

        /// <summary>Days the current cuttings have been held.</summary>
        public double DaysCuttingsHeld { get; private set; }

        public double DaysPerSetOfCuttings => Math.Max(0, Species.DaysBetweenCuttings * growthSettings.GrowthTimeScale);

        /// <summary>0 to 1 towards the next set of cuttings; 1 while cuttings are ready.</summary>
        public double CuttingsProgress
        {
            get
            {
                if (HasCuttingsReady)
                    return 1;

                var length = DaysPerSetOfCuttings;
                return length <= 0 ? 1 : Math.Min(1, DaysGrowingCuttings / length);
            }
        }

        /// <summary>Raised after CuttingsReady changes.</summary>
        public event Action<MotherPlant> CuttingsChanged;

        public void Water() => Needs.Water();

        public void Grow(double days)
        {
            if (days <= 0)
                return;

            var satisfaction = Needs.Satisfaction;
            Needs.Dry(days);

            if (HasCuttingsReady)
            {
                HoldCuttings(days);
                return;
            }

            DaysGrowingCuttings += satisfaction * days;
            if (DaysGrowingCuttings < DaysPerSetOfCuttings || Species.CuttingsPerHarvest < 1)
                return;

            DaysGrowingCuttings = 0;
            DaysCuttingsHeld = 0;
            leggyLoss = 0;
            SetCuttingsReady(Species.CuttingsPerHarvest);
        }

        /// <summary>Takes up to max cuttings. The next set starts growing once none are left.</summary>
        /// <returns>How many were taken.</returns>
        public int TakeCuttings(int max)
        {
            var taken = Math.Min(Math.Max(0, max), CuttingsReady);
            if (taken > 0)
                SetCuttingsReady(CuttingsReady - taken);
            return taken;
        }

        private void HoldCuttings(double days)
        {
            DaysCuttingsHeld += days;
            var leggyDays = DaysCuttingsHeld - Math.Max(0, growthSettings.CuttingHoldDays);
            if (leggyDays <= 0)
                return;

            // Only the part of this step past the hold limit counts towards losses.
            leggyLoss += Math.Min(days, leggyDays) * Math.Max(0, growthSettings.LeggyCuttingsLostPerDay);
            var lost = (int)leggyLoss;
            if (lost < 1)
                return;

            leggyLoss -= lost;
            SetCuttingsReady(Math.Max(0, CuttingsReady - lost));
        }

        private void SetCuttingsReady(int count)
        {
            if (count == CuttingsReady)
                return;

            CuttingsReady = count;
            CuttingsChanged?.Invoke(this);
        }
    }
}
