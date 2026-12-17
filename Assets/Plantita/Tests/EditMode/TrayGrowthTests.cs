using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    public class TrayGrowthTests
    {
        private FakeSpecies species;
        private FakeEconomySettings settings;

        [SetUp]
        public void CreateSpecies()
        {
            species = new FakeSpecies();
            settings = new FakeEconomySettings();
        }

        private Tray NewTray(PropagationSource source = PropagationSource.Cutting, int count = 24, int failedSeed = 0) =>
            new Tray(species, source, count, settings, failedSeed);

        private static void GrowDays(Tray tray, double days, double step = 0.25)
        {
            for (var grown = 0.0; grown < days - 1e-9; grown += step)
                tray.Grow(step);
        }

        [Test]
        public void CuttingAndSeedTrays_StartPropagating_PlugTraysStartAsLiners()
        {
            Assert.That(NewTray(PropagationSource.Cutting).Stage, Is.EqualTo(GrowthStage.Propagating));
            Assert.That(NewTray(PropagationSource.Seed).Stage, Is.EqualTo(GrowthStage.Propagating));
            Assert.That(NewTray(PropagationSource.Plug).Stage, Is.EqualTo(GrowthStage.Liner));
        }

        [Test]
        public void Propagating_TakesTheAuthoredDays_ThenBecomesLiner()
        {
            var tray = NewTray();

            GrowDays(tray, 9.75);
            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Propagating));

            GrowDays(tray, 0.25);
            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Liner));
        }

        [Test]
        public void Seed_AddsGerminationDays_ToPropagating()
        {
            var tray = NewTray(PropagationSource.Seed);

            GrowDays(tray, 14.75);
            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Propagating));

            GrowDays(tray, 0.25);
            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Liner));
        }

        [Test]
        public void GrowthTimeScale_ScalesEveryStage()
        {
            settings.TimeScale = 0.5;
            var tray = NewTray();

            GrowDays(tray, 5);

            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Liner));
            Assert.That(tray.StageLengthDays, Is.EqualTo(10));
        }

        [Test]
        public void GrownLiner_WaitsToBePottedOn_AndStopsGrowing()
        {
            var tray = NewTray(PropagationSource.Plug, 12);

            GrowDays(tray, 100);

            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Liner));
            Assert.That(tray.IsReadyToPotOn, Is.True);
            Assert.That(tray.IsGrowing, Is.False);
            Assert.That(tray.StageProgress, Is.EqualTo(1));
        }

        [Test]
        public void StageChanged_FiresOncePerStage_AndALongStepMovesOnlyOneStage()
        {
            var tray = NewTray();
            var stages = new List<GrowthStage>();
            tray.StageChanged += t => stages.Add(t.Stage);

            tray.Grow(1000);

            Assert.That(stages, Is.EqualTo(new[] { GrowthStage.Liner }));
        }

        [Test]
        public void Overshoot_CarriesIntoTheNextStage()
        {
            var tray = NewTray();

            tray.Grow(12);

            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Liner));
            Assert.That(tray.DaysInStage, Is.EqualTo(2).Within(1e-9));
        }

        [Test]
        public void SeedThatFailsToGerminate_LeavesWhenPropagationEnds()
        {
            var tray = NewTray(PropagationSource.Seed, 24, failedSeed: 6);
            var counts = new List<int>();
            tray.CountChanged += t => counts.Add(t.Count);
            Assert.That(tray.Count, Is.EqualTo(24));

            GrowDays(tray, 15);

            Assert.That(tray.Count, Is.EqualTo(18));
            Assert.That(counts, Is.EqualTo(new[] { 18 }));
        }

        [Test]
        public void HalfSatisfiedTray_GrowsAtHalfSpeed()
        {
            species.AlwaysHappyWithLight = false;
            var tray = NewTray();
            tray.Needs.Conditions = new GrowingConditions(0.5, 20, 1);

            GrowDays(tray, 10);

            Assert.That(tray.DaysInStage, Is.EqualTo(5).Within(1e-9));
        }
    }

    public class PlantNeedsTests
    {
        [Test]
        public void Water_DriesOverTheSpeciesInterval_ScaledByDryingRate()
        {
            var species = new FakeSpecies { WaterInterval = 10 };
            var needs = new PlantNeeds(species) { Conditions = new GrowingConditions(1, 20, 2) };

            needs.Dry(2);

            Assert.That(needs.WaterLevel, Is.EqualTo(0.6).Within(1e-9));
        }

        [Test]
        public void Water_NeverDriesBelowZero_AndWateringRefillsToFull()
        {
            var needs = new PlantNeeds(new FakeSpecies { WaterInterval = 1 });

            needs.Dry(5);
            Assert.That(needs.WaterLevel, Is.EqualTo(0));

            needs.Water();
            Assert.That(needs.WaterLevel, Is.EqualTo(1));
        }

        [Test]
        public void Satisfaction_IsTheWeakestOfWaterLightAndTemperature()
        {
            var species = new FakeSpecies { AlwaysHappyWithLight = false, AlwaysHappyWithWater = false };
            var needs = new PlantNeeds(species) { Conditions = new GrowingConditions(0.8, 5, 1) };
            needs.Dry(3);

            Assert.That(needs.WaterSatisfaction, Is.EqualTo(0.7).Within(1e-9));
            Assert.That(needs.LightSatisfaction, Is.EqualTo(0.8).Within(1e-9));
            Assert.That(needs.TemperatureSatisfaction, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(needs.Satisfaction, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(needs.IsTooCold, Is.True);
            Assert.That(needs.IsDry, Is.True);
        }

        [Test]
        public void NewNeeds_AreFullyMet()
        {
            var needs = new PlantNeeds(new FakeSpecies { AlwaysHappyWithLight = false, AlwaysHappyWithWater = false });

            Assert.That(needs.Satisfaction, Is.EqualTo(1));
        }
    }

    public class TemperatureRangeTests
    {
        private static readonly TemperatureRange Range = new TemperatureRange(10, 18, 26, 34);

        [TestCase(5, 0)]
        [TestCase(10, 0)]
        [TestCase(14, 0.5)]
        [TestCase(18, 1)]
        [TestCase(22, 1)]
        [TestCase(26, 1)]
        [TestCase(30, 0.5)]
        [TestCase(40, 0)]
        public void Satisfaction_IsFullInsideComfort_AndRampsToZeroAtTheLimits(double temperature, double expected)
        {
            Assert.That(Range.GetSatisfaction(temperature), Is.EqualTo(expected).Within(1e-9));
        }

        [Test]
        public void TooColdAndTooHot_AreOutsideTheComfortRange()
        {
            Assert.That(Range.IsTooCold(17.9), Is.True);
            Assert.That(Range.IsTooCold(18), Is.False);
            Assert.That(Range.IsTooHot(26.1), Is.True);
            Assert.That(Range.IsTooHot(26), Is.False);
        }

        [Test]
        public void ZeroWidthRamp_IsAHardEdge()
        {
            var hard = new TemperatureRange(18, 18, 26, 26);

            Assert.That(hard.GetSatisfaction(17.99), Is.EqualTo(0));
            Assert.That(hard.GetSatisfaction(18), Is.EqualTo(1));
        }

        [Test]
        public void OutOfOrderValues_AreRejected()
        {
            Assert.Throws<System.ArgumentException>(() => new TemperatureRange(20, 10, 26, 30));
        }
    }

    public class HarvestQualityTests
    {
        [TestCase(1.0, 3)]
        [TestCase(HarvestQuality.ThreeStarThreshold, 3)]
        [TestCase(HarvestQuality.ThreeStarThreshold - 0.001, 2)]
        [TestCase(HarvestQuality.TwoStarThreshold, 2)]
        [TestCase(HarvestQuality.TwoStarThreshold - 0.001, 1)]
        [TestCase(0.0, 1)]
        public void StarsFor_UsesThresholds(double averageSatisfaction, int expectedStars)
        {
            Assert.That(HarvestQuality.StarsFor(averageSatisfaction), Is.EqualTo(expectedStars));
        }

        [Test]
        public void FullyCaredForTray_FinishesAtThreeStars()
        {
            var tray = new Tray(new FakeSpecies(), PropagationSource.Cutting, 10, new FakeEconomySettings());

            for (var i = 0; i < 100; i++)
                tray.Grow(1);

            Assert.That(tray.AverageSatisfaction, Is.EqualTo(1));
            Assert.That(tray.QualityStars, Is.EqualTo(3));
        }

        [Test]
        public void Quality_IsTimeWeighted_NotTheLastStepsScore()
        {
            var species = new FakeSpecies { AlwaysHappyWithLight = false };
            var tray = new Tray(species, PropagationSource.Cutting, 10, new FakeEconomySettings());

            // 20 days at 0.25 covers 5 days of growth; 5 more at full light finishes propagating.
            tray.Needs.Conditions = new GrowingConditions(0.25, 20, 1);
            for (var i = 0; i < 20; i++)
                tray.Grow(1);
            tray.Needs.Conditions = new GrowingConditions(1, 20, 1);
            for (var i = 0; i < 5; i++)
                tray.Grow(1);

            Assert.That(tray.AverageSatisfaction, Is.EqualTo((5 + 5) / 25.0).Within(1e-9));
        }

        [Test]
        public void NeglectWhileWaitingToBeSold_DoesNotLowerQuality()
        {
            var species = new FakeSpecies { AlwaysHappyWithWater = false, WaterInterval = 1 };
            species.DaysPerStage[1] = 0;
            species.DaysPerStage[2] = 0;
            var tray = new Tray(species, PropagationSource.Plug, 6, new FakeEconomySettings());
            tray.Grow(0.01);
            Assert.That(tray.IsReadyToPotOn, Is.True);
            var starsWhenReady = tray.QualityStars;

            for (var i = 0; i < 100; i++)
                tray.Grow(1);

            Assert.That(tray.QualityStars, Is.EqualTo(starsWhenReady));
        }
    }
}
