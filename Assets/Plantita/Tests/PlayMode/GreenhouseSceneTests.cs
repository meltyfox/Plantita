// Editor-only: loads the scene by asset path, which needs the editor's scene manager.
#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Plantita.Game.Economy;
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
    /// Drives taps through SlotInteraction.TryTapAt, the method a pointer press calls, so the raycast
    /// and views are exercised in the real scene. The press-to-method wiring is covered
    /// separately by checking the bindings, because InputTestFixture resets the project-wide actions
    /// and breaks the other PlayMode tests that rely on them.
    /// </summary>
    public class GreenhouseSceneTests
    {
        private const string ScenePath = "Assets/Plantita/Scenes/Greenhouse.unity";

        private GreenhouseView greenhouse;
        private SlotInteraction interaction;
        private NurseryRunner nurseryRunner;
        private Camera viewCamera;

        [UnitySetUp]
        public IEnumerator LoadGreenhouse()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            greenhouse = Object.FindAnyObjectByType<GreenhouseView>();
            interaction = Object.FindAnyObjectByType<SlotInteraction>();
            nurseryRunner = Object.FindAnyObjectByType<NurseryRunner>();
            viewCamera = Camera.main;
            startingOwnedSlots = greenhouse.Glasshouse.Slots.Where(s => s.IsOwned).Select(s => s.Coord).ToList();
            // Most tests want room to work in; ownership is checked against the slots owned at the start.
            greenhouse.Glasshouse.KeepOwnedBlock(99, 99);
            // Every species is wanted here, so the nursery starts at the top tier.
            var tiers = nurseryRunner.Nursery.Tiers;
            if (tiers.IsGating)
                tiers.Reach(tiers.All.Max(t => t.Number));
        }

        private System.Collections.Generic.List<SlotCoord> startingOwnedSlots;

        [UnityTest]
        public IEnumerator NewNursery_OwnsATwoByTwoBlockAtTheFront_AndShowsNoTrayForTheRest()
        {
            Assert.That(startingOwnedSlots, Is.EquivalentTo(new[] { new SlotCoord(0, 0), new SlotCoord(1, 0), new SlotCoord(0, 1), new SlotCoord(1, 1) }));

            greenhouse.Glasshouse.KeepOwnedBlock(2, 2);
            yield return null;

            foreach (var slot in Glasshouse.Slots)
            {
                var view = greenhouse.GetSlotView(slot.Coord);
                Assert.That(view.ShowsOwned, Is.EqualTo(slot.IsOwned), slot.Coord.ToString());
                foreach (var part in new[] { "Soil", "Side_F", "Side_L", "Side_B", "Side_R" })
                    Assert.That(view.transform.Find(part).GetComponent<Renderer>().enabled, Is.EqualTo(slot.IsOwned), $"{slot.Coord} {part}");
            }
            Assert.That(Glasshouse.Slots.Where(s => !s.IsEmpty).All(s => s.IsOwned), Is.True, "The starter kit sits in owned slots.");
        }

        private Glasshouse Glasshouse => greenhouse.Glasshouse;

        private Vector2 ScreenPointOf(SlotCoord coord)
        {
            // Aim at the compost surface rather than the transform's base, which sits on the floor.
            var slotView = greenhouse.GetSlotView(coord);
            return viewCamera.WorldToScreenPoint(slotView.transform.position + Vector3.up * 0.3f);
        }

        private SlotCoord FirstEmptySlot() => Glasshouse.Slots.First(s => s.IsEmpty).Coord;

        [UnityTest]
        public IEnumerator Scene_BuildsOneViewPerSlot_WithLightFromEachRowsPrefab()
        {
            Assert.That(greenhouse, Is.Not.Null, "Scene has no GreenhouseView.");
            Assert.That(Glasshouse.Slots.Count, Is.EqualTo(greenhouse.Width * greenhouse.Depth));
            Assert.That(greenhouse.SlotViews.Count(), Is.EqualTo(Glasshouse.Slots.Count));

            // Rows run front to back: full daylight, then shadier.
            var front = Glasshouse.GetSlot(new SlotCoord(0, 0)).LightFactor;
            var back = Glasshouse.GetSlot(new SlotCoord(0, Glasshouse.Depth - 1)).LightFactor;
            Assert.That(front, Is.EqualTo(1).Within(1e-6));
            Assert.That(back, Is.LessThan(front));
            yield break;
        }

        [UnityTest]
        public IEnumerator NewGame_ShowsTheStarterMotherPlant_AndItsTrayOfCuttings()
        {
            var mother = greenhouse.GetSlotView(new SlotCoord(0, 0));
            var cuttings = greenhouse.GetSlotView(new SlotCoord(1, 0));

            Assert.That(mother.Slot.Mother, Is.Not.Null);
            Assert.That(cuttings.Slot.Tray, Is.Not.Null);
            Assert.That(mother.CurrentVisual, Is.Not.Null);
            Assert.That(cuttings.CurrentVisual, Is.Not.Null);
            yield break;
        }

        [UnityTest]
        public IEnumerator EverySlot_CanBeHitFromTheCamera()
        {
            // Catches a slot hidden behind scenery or off screen, which would make it untappable.
            foreach (var slot in Glasshouse.Slots)
            {
                var point = ScreenPointOf(slot.Coord);
                Assert.That(new Rect(0, 0, Screen.width, Screen.height).Contains(point), Is.True, $"Slot {slot.Coord} is off screen.");
            }
            yield break;
        }

        [UnityTest]
        public IEnumerator StartingATrayOfYoungPlants_ShowsItsLinerModel_WithOnePlantPerPlant()
        {
            var coord = FirstEmptySlot();
            // Young plants of a species with no seed stage are on sale from the start.
            var species = nurseryRunner.Catalogue.Last(s => s.CanPropagateFrom(PropagationSource.Plug) && !s.CanPropagateFrom(PropagationSource.Seed));

            Assert.That(Glasshouse.TryStartTray(coord, species, PropagationSource.Plug), Is.EqualTo(SlotActionResult.TrayStarted));
            yield return null;

            var slot = Glasshouse.GetSlot(coord);
            Assert.That(slot.Tray.Species, Is.SameAs(species));
            Assert.That(slot.Tray.Stage, Is.EqualTo(GrowthStage.Liner));
            Assert.That(greenhouse.GetSlotView(coord).CurrentVisual, Is.Not.Null);
            Assert.That(VisiblePlants(greenhouse.GetSlotView(coord)), Is.EqualTo(slot.Tray.Count));
        }

        [UnityTest]
        public IEnumerator TappingAnEmptySlot_ReportsIt_WithoutStartingAnything()
        {
            var coord = FirstEmptySlot();
            BenchSlotView tapped = null;
            interaction.SlotTapped += view => tapped = view;

            Assert.That(interaction.TryTapAt(ScreenPointOf(coord)), Is.True, "Tap did not hit a slot.");
            yield return null;

            Assert.That(tapped, Is.SameAs(greenhouse.GetSlotView(coord)));
            Assert.That(Glasshouse.GetSlot(coord).IsEmpty, Is.True, "Stock is bought by dragging it from the Buy drawer.");
        }

        [UnityTest]
        public IEnumerator StarterCuttings_ShowOnePlantModelPerPlant()
        {
            var cuttings = greenhouse.GetSlotView(new SlotCoord(1, 0));
            Assert.That(VisiblePlants(cuttings), Is.EqualTo(cuttings.Slot.Tray.Count));
            yield break;
        }

        private static int VisiblePlants(BenchSlotView view)
        {
            var model = view.CurrentVisual.transform;
            return Enumerable.Range(0, model.childCount).Count(i => model.GetChild(i).gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator TappingATray_ReportsItAsTapped_WithoutTendingIt()
        {
            var coord = new SlotCoord(1, 0);
            var tray = Glasshouse.GetSlot(coord).Tray;
            tray.Needs.Dry(1000);
            BenchSlotView tapped = null;
            interaction.SlotTapped += view => tapped = view;

            Assert.That(interaction.TryTapAt(ScreenPointOf(coord)), Is.True);
            yield return null;

            Assert.That(tapped, Is.SameAs(greenhouse.GetSlotView(coord)));
            Assert.That(tray.Needs.IsDry, Is.True, "Watering is a drag from the plant status, not a tap.");
        }

        [UnityTest]
        public IEnumerator WateringADryTray_TurnsTheCompostWet()
        {
            var coord = new SlotCoord(1, 0);
            var slotView = greenhouse.GetSlotView(coord);
            var tray = Glasshouse.GetSlot(coord).Tray;
            tray.Needs.Dry(1000); // Long enough to dry out any species.
            slotView.RefreshSoil();
            Assert.That(tray.Needs.WaterLevel, Is.EqualTo(0));
            Assert.That(slotView.ShowsDrySoil, Is.True);

            Assert.That(Glasshouse.TryWater(coord), Is.EqualTo(SlotActionResult.Watered));
            yield return null;

            // The sim keeps ticking during the frame after watering, so allow a tick or two of drying.
            Assert.That(tray.Needs.WaterLevel, Is.GreaterThan(0.9));
            Assert.That(slotView.ShowsDrySoil, Is.False);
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
