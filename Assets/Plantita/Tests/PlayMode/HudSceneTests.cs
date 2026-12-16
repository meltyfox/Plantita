// Editor-only: loads the scene by asset path, which needs the editor's scene manager.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Game.Economy;
using Plantita.Game.Greenhouse;
using Plantita.Game.Hud;
using Plantita.Game.Plants;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Plantita.Tests.PlayMode
{
    /// <summary>
    /// Runs the real HUD document in the Greenhouse scene. Screen sizes are simulated by pointing a copy of the
    /// PanelSettings at a render texture of that size, which is how the panel learns its size on a device too.
    /// </summary>
    public class HudSceneTests
    {
        private const string ScenePath = "Assets/Plantita/Scenes/Greenhouse.unity";

        private HudController hud;
        private UIDocument document;
        private Nursery nursery;
        private NurseryRunner nurseryRunner;
        private GreenhouseView greenhouse;
        private PlotInteraction interaction;
        private SeedPicker seedPicker;
        private RenderTexture panelTarget;

        [UnitySetUp]
        public IEnumerator LoadGreenhouse()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            hud = Object.FindAnyObjectByType<HudController>();
            document = hud.GetComponent<UIDocument>();
            nurseryRunner = Object.FindAnyObjectByType<NurseryRunner>();
            nursery = nurseryRunner.Nursery;
            greenhouse = Object.FindAnyObjectByType<GreenhouseView>();
            interaction = Object.FindAnyObjectByType<PlotInteraction>();
            seedPicker = Object.FindAnyObjectByType<SeedPicker>();
            yield return null;
        }

        [TearDown]
        public void ReleaseTarget()
        {
            if (panelTarget != null)
                panelTarget.Release();
            panelTarget = null;
        }

        private T Q<T>(string name) where T : VisualElement => hud.Root.Q<T>(name);

        private static void Click(Button button)
        {
            // NavigationSubmit is what a gamepad or keyboard "press" sends; Button treats it exactly like a click.
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        private IEnumerator SimulateScreen(int width, int height)
        {
            // A copy, so the shared PanelSettings asset on disk is never modified by a test.
            var settings = Object.Instantiate(document.panelSettings);
            panelTarget = new RenderTexture(width, height, 0);
            settings.targetTexture = panelTarget;
            document.panelSettings = settings;
            hud.enabled = false;
            hud.enabled = true;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hud_ShowsTheWalletsMoney_AndFollowsItThroughPlantingAndSelling()
        {
            Assert.That(Q<Label>("money").text, Is.EqualTo(nursery.Wallet.Money.ToString()));

            var coord = new PlotCoord(0, 0);
            greenhouse.Grid.TryPlant(coord, seedPicker.Selected);
            yield return null;
            Assert.That(Q<Label>("money").text, Is.EqualTo(nursery.Wallet.Money.ToString()), "After paying for seeds.");

            var plant = greenhouse.Grid.GetPlot(coord).Plant;
            for (var i = 0; i < 100 && !plant.IsFullyGrown; i++)
            {
                plant.Water();
                plant.Grow(10);
            }
            Assert.That(greenhouse.Grid.TryHarvest(coord, out _), Is.EqualTo(PlotActionResult.Harvested));
            yield return null;

            Assert.That(Q<Label>("money").text, Is.EqualTo(nursery.Wallet.Money.ToString()), "After selling the harvest.");
            Assert.That(hud.ToastText, Is.Not.Empty);
        }

        [UnityTest]
        public IEnumerator SeedTray_HasOneButtonPerSpecies_AndClickingOneSelectsIt()
        {
            var tray = Q<VisualElement>("seed-tray");
            Assert.That(tray.childCount, Is.EqualTo(nurseryRunner.Catalogue.Length));

            var mushroom = nurseryRunner.Catalogue.First(s => s.name == "Mushroom");
            Click(hud.SeedTray.ButtonFor(mushroom));
            yield return null;

            Assert.That(seedPicker.Selected, Is.SameAs(mushroom));
            Assert.That(hud.SeedTray.ButtonFor(mushroom).ClassListContains("seed-button--selected"), Is.True);
        }

        [UnityTest]
        public IEnumerator ClickingALockedSeed_OpensTheShop_WhereUnlockingSelectsIt()
        {
            var tomato = nurseryRunner.Catalogue.First(s => s.name == "Tomato");
            Assume.That(nursery.Shop.IsUnlocked(tomato), Is.False);
            nursery.Wallet.Earn(tomato.UnlockCost);

            Click(hud.SeedTray.ButtonFor(tomato));
            yield return null;
            Assert.That(hud.Shop.IsOpen, Is.True);
            Assert.That(seedPicker.Selected, Is.Not.SameAs(tomato), "A locked seed must not be selectable.");

            Click(hud.Shop.UnlockButtonFor(tomato));
            yield return null;

            Assert.That(nursery.Shop.IsUnlocked(tomato), Is.True);
            Assert.That(seedPicker.Selected, Is.SameAs(tomato));
        }

        [UnityTest]
        public IEnumerator NewOrders_AppearOnTheBoard_AndLeaveItWhenFilled()
        {
            var runner = Object.FindAnyObjectByType<Plantita.Game.Timing.SimRunner>();
            runner.Simulation.Clock.RunTicks(1);
            yield return null;

            var list = Q<VisualElement>("order-list");
            Assert.That(list.childCount, Is.EqualTo(nursery.Orders.OpenOrders.Count));
            Assert.That(list.childCount, Is.GreaterThan(0));

            var order = nursery.Orders.OpenOrders[0];
            for (var i = 0; i < order.Quantity; i++)
                nursery.Orders.Deliver(order.Species, 3);
            yield return null;

            Assert.That(list.childCount, Is.EqualTo(nursery.Orders.OpenOrders.Count));
        }

        [UnityTest]
        public IEnumerator TappingTheSeedTray_DoesNotTendTheBedBehindIt()
        {
            var tray = Q<VisualElement>("seed-tray");
            var overTray = UiHitTest.PanelToScreen(tray.panel, tray.worldBound.center);

            Assert.That(interaction.IsOverBlockingUi(overTray), Is.True);
            Assert.That(interaction.TryTendAt(overTray), Is.False);
            yield break;
        }

        [UnityTest]
        public IEnumerator PanelToScreen_UsesInputSystemCoordinates_WithTheTopBarNearTheTop()
        {
            // Input System screen space has its origin bottom-left; a flipped conversion would put the top bar low.
            var topBar = Q<VisualElement>("top-bar");
            var screen = UiHitTest.PanelToScreen(topBar.panel, topBar.worldBound.center);

            Assert.That(screen.y, Is.GreaterThan(Screen.height * 0.5f));
            yield break;
        }

        [UnityTest]
        public IEnumerator EmptyAreasOfTheHud_LetTapsThroughToTheBeds()
        {
            // The middle of the screen is open greenhouse in every layout.
            var centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            Assert.That(interaction.IsOverBlockingUi(centre), Is.False);
            yield break;
        }

        [UnityTest]
        public IEnumerator Hud_PicksLandscapeOrPortrait_FromTheScreenShape(
            [Values(1920, 1080, 2400, 1280)] int width)
        {
            var height = width == 1080 ? 1920 : width == 2400 ? 1080 : width == 1280 ? 800 : 1080;
            yield return SimulateScreen(width, height);

            var portrait = height > width;
            Assert.That(hud.Root.ClassListContains(ResponsiveLayout.PortraitClass), Is.EqualTo(portrait));
            Assert.That(hud.Root.ClassListContains(ResponsiveLayout.LandscapeClass), Is.EqualTo(!portrait));
        }

        [UnityTest]
        public IEnumerator HudPanels_FitOnScreen_WithoutOverlapping(
            [Values(1920, 1080, 2400, 1280)] int width)
        {
            var height = width == 1080 ? 1920 : width == 2400 ? 1080 : width == 1280 ? 800 : 1080;
            yield return SimulateScreen(width, height);

            // Fill the board so the layout is checked at its largest.
            var runner = Object.FindAnyObjectByType<Plantita.Game.Timing.SimRunner>();
            runner.Simulation.Clock.RunTicks(4 * 400);
            yield return null;
            yield return null;
            Assume.That(Q<VisualElement>("order-list").childCount, Is.GreaterThanOrEqualTo(3));

            var panelRect = hud.Root.panel.visualTree.worldBound;
            var names = new[] { "top-bar", "order-board", "inspector", "seed-tray" };
            var rects = names.ToDictionary(n => n, n => Q<VisualElement>(n).worldBound);

            foreach (var pair in rects)
            {
                Assert.That(pair.Value.width, Is.GreaterThan(0), $"{pair.Key} has no size.");
                Assert.That(Contains(panelRect, pair.Value), Is.True, $"{pair.Key} {pair.Value} spills off the {panelRect} panel at {width}x{height}.");
            }

            for (var i = 0; i < names.Length; i++)
            for (var j = i + 1; j < names.Length; j++)
                Assert.That(rects[names[i]].Overlaps(rects[names[j]]), Is.False,
                    $"{names[i]} {rects[names[i]]} overlaps {names[j]} {rects[names[j]]} at {width}x{height}.");

            if (height > width)
            {
                // Portrait stacks everything in one column: the board sits under the top bar and the tray spans the screen.
                Assert.That(rects["order-board"].yMin, Is.GreaterThanOrEqualTo(rects["top-bar"].yMax), "Board should sit under the top bar.");
                Assert.That(rects["seed-tray"].width, Is.GreaterThan(panelRect.width * 0.85f), "Tray should span the screen.");
                Assert.That(rects["inspector"].yMax, Is.LessThanOrEqualTo(rects["seed-tray"].yMin + 0.5f), "Inspector should sit above the tray.");
            }
        }

        [UnityTest]
        public IEnumerator EveryBed_IsOnScreenAndClearOfTheHud(
            [Values(1920, 1080, 2400, 1280)] int width)
        {
            var height = width == 1080 ? 1920 : width == 2400 ? 1080 : width == 1280 ? 800 : 1080;
            yield return SimulateScreen(width, height);

            // The camera renders to a texture of the same shape, so its aspect and GreenhouseCameraFit match the simulated screen.
            var viewCamera = Camera.main;
            var cameraTarget = new RenderTexture(width, height, 24);
            viewCamera.targetTexture = cameraTarget;
            yield return null;
            yield return null;

            var panel = hud.Root.panel;
            var panelSize = panel.visualTree.layout.size;
            try
            {
                foreach (var plot in greenhouse.Grid.Plots)
                {
                    var viewport = viewCamera.WorldToViewportPoint(greenhouse.GetPlotView(plot.Coord).transform.position + Vector3.up * 0.3f);
                    Assert.That(viewport.x, Is.InRange(0f, 1f), $"Bed {plot.Coord} is off screen at {width}x{height}.");
                    Assert.That(viewport.y, Is.InRange(0f, 1f), $"Bed {plot.Coord} is off screen at {width}x{height}.");

                    var panelPoint = new Vector2(viewport.x * panelSize.x, (1 - viewport.y) * panelSize.y);
                    Assert.That(panel.Pick(panelPoint), Is.Null, $"Bed {plot.Coord} is under the HUD at {width}x{height}.");
                }
            }
            finally
            {
                viewCamera.targetTexture = null;
                cameraTarget.Release();
            }
        }

        private static bool Contains(Rect outer, Rect inner) =>
            inner.xMin >= outer.xMin - 0.5f && inner.yMin >= outer.yMin - 0.5f &&
            inner.xMax <= outer.xMax + 0.5f && inner.yMax <= outer.yMax + 0.5f;
    }
}
#endif
