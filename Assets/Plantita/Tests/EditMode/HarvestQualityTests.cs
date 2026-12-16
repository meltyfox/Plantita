using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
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
        public void FullyCaredForPlant_HarvestsAtThreeStars()
        {
            var sim = new Simulation();
            var plant = sim.SpawnPlant(new FakeSpecies());

            sim.Clock.RunTicks(10_000);

            Assert.That(plant.IsFullyGrown, Is.True);
            Assert.That(plant.AverageSatisfaction, Is.EqualTo(1).Within(1e-9));
            Assert.That(plant.QualityStars, Is.EqualTo(3));
        }

        [Test]
        public void PlantInHalfShade_HarvestsAtOneStar()
        {
            var sim = new Simulation();
            var plant = sim.SpawnPlant(new FakeSpecies { AlwaysHappyWithLight = false });
            plant.LightLevel = 0.5;

            sim.Clock.RunTicks(100_000);

            Assert.That(plant.IsFullyGrown, Is.True);
            Assert.That(plant.AverageSatisfaction, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(plant.QualityStars, Is.EqualTo(1));
        }

        [Test]
        public void Quality_IsTimeWeighted_NotTheLastTicksScore()
        {
            var species = new FakeSpecies { AlwaysHappyWithLight = false };
            species.SecondsPerStage[0] = 10;
            species.SecondsPerStage[1] = 0;
            species.SecondsPerStage[2] = 0;
            var sim = new Simulation();
            var plant = sim.SpawnPlant(species);

            // 20 s at 0.25 covers 5 s of growth; the last 5 s at full light finishes Seed.
            plant.LightLevel = 0.25;
            sim.Clock.RunTicks(SimClock.TicksPerSecond * 20);
            plant.LightLevel = 1;
            sim.Clock.RunTicks(10_000);

            // (20 * 0.25 + 5 * 1 + two zero-length stage ticks at 1) / (25 s + two ticks)
            var growingSeconds = 25 + 2 * SimClock.SecondsPerTick;
            var expected = (5 + 5 + 2 * SimClock.SecondsPerTick) / growingSeconds;
            Assert.That(plant.AverageSatisfaction, Is.EqualTo(expected).Within(1e-9));
        }

        [Test]
        public void NeglectAfterFullyGrown_DoesNotLowerQuality()
        {
            var species = new FakeSpecies { DrainPerSecond = 1, AlwaysHappyWithWater = false };
            species.SecondsPerStage[0] = 0;
            species.SecondsPerStage[1] = 0;
            species.SecondsPerStage[2] = 0;
            var sim = new Simulation();
            var plant = sim.SpawnPlant(species);
            sim.Clock.RunTicks(3);
            Assert.That(plant.IsFullyGrown, Is.True);
            var starsWhenGrown = plant.QualityStars;

            sim.Clock.RunTicks(10_000);

            Assert.That(plant.QualityStars, Is.EqualTo(starsWhenGrown));
        }
    }
}
