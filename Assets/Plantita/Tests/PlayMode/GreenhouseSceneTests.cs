// Editor-only: loads the scene by asset path, which needs the editor's scene manager.
#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Plantita.Game.Greenhouse;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Plantita.Tests.PlayMode
{
    /// <summary>
    /// Drives taps through PlotInteraction.TryTendAt, the method a pointer press calls, so the raycast,
    /// seed picker and views are exercised in the real scene. The press-to-method wiring is covered
    /// separately by checking the bindings, because InputTestFixture resets the project-wide actions
    /// and breaks the other PlayMode tests that rely on them.
    /// </summary>
    public class GreenhouseSceneTests
    {
        private const string ScenePath = "Assets/Plantita/Scenes/Greenhouse.unity";

        private GreenhouseView greenhouse;
        private PlotInteraction interaction;
        private SeedPicker seedPicker;
        private Camera viewCamera;

        [UnitySetUp]
        public IEnumerator LoadGreenhouse()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            greenhouse = Object.FindAnyObjectByType<GreenhouseView>();
            interaction = Object.FindAnyObjectByType<PlotInteraction>();
            seedPicker = Object.FindAnyObjectByType<SeedPicker>();
            viewCamera = Camera.main;
        }

        private Vector2 ScreenPointOf(PlotCoord coord)
        {
            // Aim at the soil surface rather than the transform's base, which sits on the floor.
            var plotView = greenhouse.GetPlotView(coord);
            return viewCamera.WorldToScreenPoint(plotView.transform.position + Vector3.up * 0.3f);
        }

        [UnityTest]
        public IEnumerator Scene_BuildsOnePlotPerCell_WithLightFromEachRowsPrefab()
        {
            Assert.That(greenhouse, Is.Not.Null, "Scene has no GreenhouseView.");
            Assert.That(greenhouse.Grid.Plots.Count, Is.EqualTo(greenhouse.Grid.Width * greenhouse.Grid.Depth));
            Assert.That(greenhouse.PlotViews.Count(), Is.EqualTo(greenhouse.Grid.Plots.Count));

            // Rows run front to back: full sun, then shadier.
            var front = greenhouse.Grid.GetPlot(new PlotCoord(0, 0)).LightLevel;
            var back = greenhouse.Grid.GetPlot(new PlotCoord(0, greenhouse.Grid.Depth - 1)).LightLevel;
            Assert.That(front, Is.EqualTo(1).Within(1e-6));
            Assert.That(back, Is.LessThan(front));
            yield break;
        }

        [UnityTest]
        public IEnumerator EveryPlot_CanBeHitFromTheCamera()
        {
            // Catches a plot hidden behind scenery or off screen, which would make it untappable.
            foreach (var plot in greenhouse.Grid.Plots)
            {
                var point = ScreenPointOf(plot.Coord);
                Assert.That(new Rect(0, 0, Screen.width, Screen.height).Contains(point), Is.True, $"Plot {plot.Coord} is off screen.");
            }
            yield break;
        }

        [UnityTest]
        public IEnumerator TappingAnEmptyBed_PlantsTheSelectedSeed_AndShowsItsSeedModel()
        {
            var coord = new PlotCoord(1, 0);
            seedPicker.Select(2);

            Assert.That(interaction.TryTendAt(ScreenPointOf(coord)), Is.True, "Tap did not hit a plot.");
            yield return null;

            var plot = greenhouse.Grid.GetPlot(coord);
            Assert.That(plot.IsEmpty, Is.False, "Tap did not plant.");
            Assert.That(plot.Plant.Species, Is.SameAs(seedPicker.Selected));
            Assert.That(plot.Plant.Stage, Is.EqualTo(GrowthStage.Seed));
            Assert.That(greenhouse.GetPlotView(coord).CurrentVisual, Is.Not.Null);
            Assert.That(interaction.LastResult, Is.EqualTo(PlotActionResult.Planted));
        }

        [UnityTest]
        public IEnumerator TappingADryPlant_WatersIt_AndTheSoilTurnsWet()
        {
            var coord = new PlotCoord(2, 1);
            var plotView = greenhouse.GetPlotView(coord);
            greenhouse.Grid.TryPlant(coord, seedPicker.Selected);
            var plant = greenhouse.Grid.GetPlot(coord).Plant;
            plant.Grow(1000); // Long enough to dry out any species.
            plotView.RefreshSoil();
            Assert.That(plant.WaterLevel, Is.EqualTo(0));
            Assert.That(plotView.ShowsDrySoil, Is.True);

            interaction.TryTendAt(ScreenPointOf(coord));
            yield return null;

            Assert.That(interaction.LastResult, Is.EqualTo(PlotActionResult.Watered));
            // The sim keeps ticking during the frame after the tap, so allow a tick or two of drain.
            Assert.That(plant.WaterLevel, Is.GreaterThan(0.9));
            Assert.That(plotView.ShowsDrySoil, Is.False);
        }

        [UnityTest]
        public IEnumerator TappingTheSeedPicker_DoesNotTendTheBedBehindIt()
        {
            // Bottom-left corner is inside the picker panel.
            var overPicker = new Vector2(30, 30);
            Assume.That(seedPicker.ContainsScreenPoint(overPicker), Is.True);

            Assert.That(interaction.TryTendAt(overPicker), Is.False);
            yield break;
        }

        [UnityTest]
        public IEnumerator TendAndPointActions_AreBoundToPointer_SoMouseAndTouchShareOnePath()
        {
            var player = InputSystem.actions.FindActionMap("Player");
            var tend = player.FindAction("Tend");
            var point = player.FindAction("Point");

            Assert.That(tend.bindings.Select(b => b.path), Has.Member("<Pointer>/press"));
            Assert.That(point.bindings.Select(b => b.path), Has.Member("<Pointer>/position"));
            Assert.That(tend.enabled, Is.True);
            yield break;
        }
    }
}
#endif
