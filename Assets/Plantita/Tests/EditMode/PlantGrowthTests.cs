using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class PlantGrowthTests
    {
        // Plain C# stand-in for the ScriptableObject, which is the point of the interface:
        // the sim is testable without creating Unity assets.
        private sealed class FakeSpecies : ISpeciesDefinition
        {
            public readonly double[] SecondsPerStage = { 10, 20, 30, 0 };
            public string DisplayName => "Fake";
            public double GetSecondsInStage(GrowthStage stage) => SecondsPerStage[(int)stage];
        }

        private static Dictionary<GrowthStage, long> RecordTickOfEachStage(Simulation sim, Plant plant, int ticksToRun)
        {
            var reachedAt = new Dictionary<GrowthStage, long>();
            plant.StageChanged += p => reachedAt.Add(p.Stage, sim.Clock.TickCount);
            sim.Clock.RunTicks(ticksToRun);
            return reachedAt;
        }

        [Test]
        public void NewPlant_StartsAsSeed()
        {
            var plant = new Plant(new FakeSpecies());

            Assert.That(plant.Stage, Is.EqualTo(GrowthStage.Seed));
            Assert.That(plant.IsFullyGrown, Is.False);
        }

        [Test]
        public void Plant_ReachesEachStage_OnTheExactTickItsDurationsAddUpTo()
        {
            var sim = new Simulation();
            var plant = sim.SpawnPlant(new FakeSpecies());

            var reachedAt = RecordTickOfEachStage(sim, plant, ticksToRun: 1000);

            // 10 s, +20 s, +30 s at 4 ticks per second.
            Assert.That(reachedAt[GrowthStage.Sprout], Is.EqualTo(40));
            Assert.That(reachedAt[GrowthStage.Young], Is.EqualTo(120));
            Assert.That(reachedAt[GrowthStage.Mature], Is.EqualTo(240));
            Assert.That(plant.IsFullyGrown, Is.True);
        }

        [Test]
        public void StageChanged_FiresOncePerStage_InOrder_AndNeverAfterMature()
        {
            var sim = new Simulation();
            var plant = sim.SpawnPlant(new FakeSpecies());
            var stagesSeen = new List<GrowthStage>();
            plant.StageChanged += p => stagesSeen.Add(p.Stage);

            sim.Clock.RunTicks(10_000);

            Assert.That(stagesSeen, Is.EqualTo(new[] { GrowthStage.Sprout, GrowthStage.Young, GrowthStage.Mature }));
        }

        [Test]
        public void ZeroLengthStages_AdvanceOneStagePerTick()
        {
            var species = new FakeSpecies();
            species.SecondsPerStage[0] = 0;
            species.SecondsPerStage[1] = 0;
            var sim = new Simulation();
            var plant = sim.SpawnPlant(species);

            sim.Clock.RunTicks(1);
            Assert.That(plant.Stage, Is.EqualTo(GrowthStage.Sprout));

            sim.Clock.RunTicks(1);
            Assert.That(plant.Stage, Is.EqualTo(GrowthStage.Young));
        }

        [Test]
        public void StageLengthThatIsNotWholeTicks_DoesNotDriftOverStages()
        {
            var species = new FakeSpecies();
            species.SecondsPerStage[0] = 0.3;
            species.SecondsPerStage[1] = 0.3;
            species.SecondsPerStage[2] = 0.3;
            var sim = new Simulation();
            var plant = sim.SpawnPlant(species);

            var reachedAt = RecordTickOfEachStage(sim, plant, ticksToRun: 10);

            // Cumulative 0.3, 0.6, 0.9 s land in ticks 2, 3 and 4 (0.5, 0.75, 1.0 s) because overshoot carries.
            Assert.That(reachedAt[GrowthStage.Sprout], Is.EqualTo(2));
            Assert.That(reachedAt[GrowthStage.Young], Is.EqualTo(3));
            Assert.That(reachedAt[GrowthStage.Mature], Is.EqualTo(4));
        }

        [Test]
        public void EditingSpeciesDuringGrowth_TakesEffectOnTheNextTick()
        {
            var species = new FakeSpecies();
            var sim = new Simulation();
            var plant = sim.SpawnPlant(species);
            sim.Clock.RunTicks(20); // 5 of 10 seconds into Seed.

            species.SecondsPerStage[0] = 5;
            sim.Clock.RunTicks(1);

            Assert.That(plant.Stage, Is.EqualTo(GrowthStage.Sprout));
        }

        [Test]
        public void StageProgress_ReportsFractionOfCurrentStage()
        {
            var sim = new Simulation();
            var plant = sim.SpawnPlant(new FakeSpecies());

            sim.Clock.RunTicks(20); // 5 of 10 seconds into Seed.

            Assert.That(plant.StageProgress, Is.EqualTo(0.5).Within(1e-9));
        }

        [Test]
        public void RemovedPlant_StopsGrowing()
        {
            var sim = new Simulation();
            var plant = sim.SpawnPlant(new FakeSpecies());

            sim.RemovePlant(plant);
            sim.Clock.RunTicks(1000);

            Assert.That(plant.Stage, Is.EqualTo(GrowthStage.Seed));
            Assert.That(sim.Plants, Is.Empty);
        }

        [Test]
        public void SameTickCount_GivesSameState_RegardlessOfSpeedOrFrameRate()
        {
            var atNormal = new Simulation();
            var plantAtNormal = atNormal.SpawnPlant(new FakeSpecies());
            for (var i = 0; i < 60 * 30; i++)
                atNormal.Clock.Advance(1.0 / 60);

            var atFast = new Simulation();
            atFast.Clock.Speed = SimSpeed.Fast;
            var plantAtFast = atFast.SpawnPlant(new FakeSpecies());
            for (var i = 0; i < 144 * 10; i++)
                atFast.Clock.Advance(1.0 / 144);

            Assert.That(atFast.Clock.TickCount, Is.EqualTo(atNormal.Clock.TickCount));
            Assert.That(plantAtFast.Stage, Is.EqualTo(plantAtNormal.Stage));
            Assert.That(plantAtFast.SecondsInStage, Is.EqualTo(plantAtNormal.SecondsInStage));
        }
    }
}
