using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class PlantNeedsTests
    {
        [Test]
        public void Water_DrainsAtTheSpeciesRatePerSimSecond()
        {
            var species = new FakeSpecies { DrainPerSecond = 0.1 };
            var sim = new Simulation();
            var plant = sim.SpawnPlant(species);

            sim.Clock.RunTicks(SimClock.TicksPerSecond * 4);

            Assert.That(plant.WaterLevel, Is.EqualTo(0.6).Within(1e-9));
        }

        [Test]
        public void Water_NeverDrainsBelowZero()
        {
            var sim = new Simulation();
            var plant = sim.SpawnPlant(new FakeSpecies { DrainPerSecond = 1 });

            sim.Clock.RunTicks(100);

            Assert.That(plant.WaterLevel, Is.EqualTo(0));
        }

        [Test]
        public void Watering_RefillsToFull()
        {
            var sim = new Simulation();
            var plant = sim.SpawnPlant(new FakeSpecies { DrainPerSecond = 0.5 });
            sim.Clock.RunTicks(4);

            plant.Water();

            Assert.That(plant.WaterLevel, Is.EqualTo(1));
        }

        [Test]
        public void Satisfaction_IsSetByTheWeakestNeed()
        {
            var plant = new Plant(new FakeSpecies { AlwaysHappyWithLight = false }) { LightLevel = 0.3 };

            Assert.That(plant.Satisfaction, Is.EqualTo(0.3).Within(1e-9));
        }

        [Test]
        public void HalfSatisfiedPlant_GrowsAtHalfSpeed()
        {
            var species = new FakeSpecies { AlwaysHappyWithLight = false };
            var sim = new Simulation();
            var plant = sim.SpawnPlant(species);
            plant.LightLevel = 0.5;

            // Seed lasts 10 s at full satisfaction, so 20 s at half.
            sim.Clock.RunTicks(SimClock.TicksPerSecond * 20 - 1);
            Assert.That(plant.Stage, Is.EqualTo(GrowthStage.Seed));

            sim.Clock.RunTicks(1);
            Assert.That(plant.Stage, Is.EqualTo(GrowthStage.Sprout));
        }

        [Test]
        public void DryPlant_StopsGrowing_ButDoesNotDie_AndResumesWhenWatered()
        {
            var species = new FakeSpecies { DrainPerSecond = 1, AlwaysHappyWithWater = false };
            var sim = new Simulation();
            var plant = sim.SpawnPlant(species);

            sim.Clock.RunTicks(SimClock.TicksPerSecond * 60);
            var progressWhileDry = plant.SecondsInStage;
            sim.Clock.RunTicks(SimClock.TicksPerSecond * 60);

            Assert.That(plant.SecondsInStage, Is.EqualTo(progressWhileDry), "A dry plant should be stalled.");
            Assert.That(sim.Plants, Contains.Item(plant));

            plant.Water();
            sim.Clock.RunTicks(1);

            Assert.That(plant.SecondsInStage, Is.GreaterThan(progressWhileDry));
        }

        [Test]
        public void LightLevel_IsClampedToZeroToOne()
        {
            var plant = new Plant(new FakeSpecies());

            plant.LightLevel = 2;
            Assert.That(plant.LightLevel, Is.EqualTo(1));

            plant.LightLevel = -1;
            Assert.That(plant.LightLevel, Is.EqualTo(0));
        }

        [Test]
        public void EditingDrainRateDuringPlay_TakesEffectOnTheNextTick()
        {
            var species = new FakeSpecies();
            var sim = new Simulation();
            var plant = sim.SpawnPlant(species);
            sim.Clock.RunTicks(10);
            Assert.That(plant.WaterLevel, Is.EqualTo(1));

            species.DrainPerSecond = 0.4;
            sim.Clock.RunTicks(1);

            Assert.That(plant.WaterLevel, Is.EqualTo(1 - 0.4 * SimClock.SecondsPerTick).Within(1e-9));
        }
    }
}
