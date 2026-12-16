// Editor-only: loads the sandbox scene by asset path, which needs the editor's scene manager.
#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Plantita.Game.Plants;
using Plantita.Game.Timing;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;

namespace Plantita.Tests.PlayMode
{
    public class PlantGrowthSceneTests
    {
        private const string ScenePath = "Assets/Plantita/Scenes/Sandbox/PlantGrowth.unity";

        private SimRunner runner;
        private PlantView plantView;

        [UnitySetUp]
        public IEnumerator LoadSandboxScene()
        {
            // Loads by path so the sandbox scene doesn't have to be added to the build's scene list.
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; // Let Start run so the plant is spawned.

            runner = Object.FindAnyObjectByType<SimRunner>();
            plantView = Object.FindAnyObjectByType<PlantView>();
        }

        [UnityTest]
        public IEnumerator Scene_SpawnsOnePlantAsSeed_WithItsVisual()
        {
            Assert.That(runner, Is.Not.Null, "Scene has no SimRunner.");
            Assert.That(plantView, Is.Not.Null, "Scene has no PlantView.");
            Assert.That(runner.Simulation.Plants, Has.Count.EqualTo(1));
            Assert.That(plantView.Plant.Stage, Is.EqualTo(GrowthStage.Seed));
            Assert.That(plantView.CurrentVisual, Is.Not.Null);
            yield break;
        }

        [UnityTest]
        public IEnumerator Clock_AdvancesWithFrames()
        {
            var startTick = runner.Simulation.Clock.TickCount;

            yield return new WaitForSecondsRealtime(0.6f);

            Assert.That(runner.Simulation.Clock.TickCount, Is.GreaterThan(startTick));
        }

        [UnityTest]
        public IEnumerator StageChange_SwapsTheVisual()
        {
            var seedVisual = plantView.CurrentVisual;
            var plant = plantView.Plant;
            var ticksToSprout = (int)System.Math.Ceiling(plant.Species.GetSecondsInStage(GrowthStage.Seed) * SimClock.TicksPerSecond);

            runner.Simulation.Clock.RunTicks(ticksToSprout);
            yield return null; // Destroy is deferred to end of frame.

            Assert.That(plant.Stage, Is.EqualTo(GrowthStage.Sprout));
            Assert.That(seedVisual == null, Is.True, "Seed visual should have been destroyed.");
            Assert.That(plantView.CurrentVisual, Is.Not.Null);
            Assert.That(plantView.CurrentVisual.transform.parent, Is.EqualTo(plantView.transform));
        }
    }
}
#endif

