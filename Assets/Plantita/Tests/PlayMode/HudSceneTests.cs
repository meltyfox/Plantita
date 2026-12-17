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
        private SlotInteraction interaction;
        private StockPicker stockPicker;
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
            interaction = Object.FindAnyObjectByType<SlotInteraction>();
            stockPicker = Object.FindAnyObjectByType<StockPicker>();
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

        private Plantita.Game.Timing.SimRunner Runner => Object.FindAnyObjectByType<Plantita.Game.Timing.SimRunner>();

        // 12 ticks is one 3-second day at 4 ticks per second.
        private void RunDays(int days) => Runner.Simulation.Clock.RunTicks(days * 12);

        /// <summary>Accepts offers as they arrive until the board holds at least count cards.</summary>
        private void FillContractBoard(int count)
        {
            for (var day = 0; day < 400 && nursery.Contracts.Offers.Count + nursery.Contracts.Active.Count < count; day++)
            {
                if (nursery.Contracts.Offers.Count > 0 && nursery.Contracts.Active.Count < 2)
                    nursery.Contracts.TryAccept(nursery.Contracts.Offers[0]);
                RunDays(1);
            }
        }

        [UnityTest]
        public IEnumerator Hud_ShowsTheWalletsMoneyInPounds_AndFollowsItThroughBuyingStock()
        {
            Assert.That(Q<Label>("money").text, Is.EqualTo(HudText.Money(nursery.Wallet.Money)));

            var coord = greenhouse.Glasshouse.Slots.First(s => s.IsEmpty).Coord;
            Assert.That(greenhouse.Glasshouse.TryStartTray(coord, stockPicker.Selected, Sim.Plants.PropagationSource.Plug),
                Is.EqualTo(SlotActionResult.TrayStarted));
            yield return null;

            Assert.That(Q<Label>("money").text, Is.EqualTo(HudText.Money(nursery.Wallet.Money)), "After paying for plugs.");
            Assert.That(Q<Label>("money").text, Does.StartWith("£"));
        }

        [UnityTest]
        public IEnumerator DayLabel_ShowsTheCalendar()
        {
            Assert.That(Q<Label>("day").text, Is.EqualTo("Wk 1 · Mon · Spring, Yr 1"));

            RunDays(8);
            // One frame for the HUD to read the sim, one for data binding to update the label.
            yield return null;
            yield return null;

            Assert.That(Q<Label>("day").text, Is.EqualTo("Wk 2 · Tue · Spring, Yr 1"));
        }

        [UnityTest]
        public IEnumerator StockTray_HasOneButtonPerSpecies_AndClickingOneSelectsItsPlugs()
        {
            var tray = Q<VisualElement>("stock-tray");
            Assert.That(tray.childCount, Is.EqualTo(nurseryRunner.Catalogue.Length));

            var species = nurseryRunner.Catalogue.Last();
            Click(hud.StockTray.ButtonFor(species));
            yield return null;

            Assert.That(stockPicker.Selected, Is.SameAs(species));
            Assert.That(stockPicker.Kind, Is.EqualTo(StockKind.Plug));
            Assert.That(hud.StockTray.ButtonFor(species).ClassListContains("stock-button--selected"), Is.True);
        }

        [UnityTest]
        public IEnumerator SourceTabs_SwitchWhatAnEmptySlotStarts_AndEachButtonShowsThatSourcesCost()
        {
            var withCuttings = nurseryRunner.Catalogue.First(s => s.CanPropagateFrom(Sim.Plants.PropagationSource.Cutting));
            var withoutCuttings = nurseryRunner.Catalogue.First(s => !s.CanPropagateFrom(Sim.Plants.PropagationSource.Cutting));
            stockPicker.Select(withCuttings, StockKind.Plug);

            Click(hud.StockTray.TabFor(StockKind.MotherPlant));
            yield return null;

            Assert.That(stockPicker.Kind, Is.EqualTo(StockKind.MotherPlant));
            Assert.That(stockPicker.Selected, Is.SameAs(withCuttings), "Switching source keeps the species.");
            Assert.That(hud.StockTray.TabFor(StockKind.MotherPlant).ClassListContains("source-tab--selected"), Is.True);
            Assert.That(hud.StockTray.ButtonFor(withCuttings).Q<Label>("cost").text, Is.EqualTo(HudText.Money(withCuttings.MotherPlantPrice)));
            Assert.That(hud.StockTray.ButtonFor(withoutCuttings).ClassListContains("stock-button--unavailable"), Is.True);

            Click(hud.StockTray.TabFor(StockKind.Plug));
            yield return null;

            Assert.That(stockPicker.Kind, Is.EqualTo(StockKind.Plug));
            Assert.That(hud.StockTray.ButtonFor(withoutCuttings).ClassListContains("stock-button--unavailable"), Is.False);
            Assert.That(hud.StockTray.ButtonFor(withCuttings).Q<Label>("cost").text,
                Is.EqualTo(HudText.Money(StockTrayView.CostFor(withCuttings, StockKind.Plug))));
        }

        [UnityTest]
        public IEnumerator SupplierMotherPlantButton_SelectsAMotherPlant_AndClosesTheSupplier()
        {
            var species = nurseryRunner.Catalogue.First();
            hud.Shop.Open();
            nursery.Wallet.Earn(species.MotherPlantPrice);
            yield return null;

            Click(hud.Shop.BuyMotherButtonFor(species));
            yield return null;

            Assert.That(stockPicker.Selected, Is.SameAs(species));
            Assert.That(stockPicker.Kind, Is.EqualTo(StockKind.MotherPlant));
            Assert.That(hud.Shop.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator ContractOffers_AppearOnTheBoard_TappingOneAcceptsIt_AndFinishedOnesLeave()
        {
            var list = Q<VisualElement>("contract-list");
            Assert.That(nursery.Contracts.Offers.Count, Is.GreaterThan(0), "The first offer arrives on the first morning.");
            Assert.That(list.childCount, Is.EqualTo(nursery.Contracts.Offers.Count));

            var offer = nursery.Contracts.Offers[0];
            using (var click = ClickEvent.GetPooled())
            {
                click.target = list[0];
                list[0].SendEvent(click);
            }
            yield return null;
            Assert.That(offer.IsAccepted, Is.True);

            RunDays(offer.DeliveryIntervalDays * offer.TotalDeliveries);
            yield return null;

            Assert.That(list.childCount, Is.EqualTo(nursery.Contracts.Offers.Count + nursery.Contracts.Active.Count));
            Assert.That(nursery.Contracts.Active, Has.No.Member(offer));
        }

        [UnityTest]
        public IEnumerator TappingTheStockTray_DoesNotTendTheSlotBehindIt()
        {
            var tray = Q<VisualElement>("stock-tray");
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
        public IEnumerator EmptyAreasOfTheHud_LetTapsThroughToTheBenches()
        {
            // The middle of the screen is open glasshouse in every layout.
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
            FillContractBoard(3);
            yield return null;
            yield return null;
            Assume.That(Q<VisualElement>("contract-list").childCount, Is.GreaterThanOrEqualTo(3));

            var panelRect = hud.Root.panel.visualTree.worldBound;
            var names = new[] { "top-bar", "contract-board", "inspector", "stock-tray" };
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
                Assert.That(rects["contract-board"].yMin, Is.GreaterThanOrEqualTo(rects["top-bar"].yMax), "Board should sit under the top bar.");
                Assert.That(rects["stock-tray"].width, Is.GreaterThan(panelRect.width * 0.85f), "Tray should span the screen.");
                Assert.That(rects["inspector"].yMax, Is.LessThanOrEqualTo(rects["stock-tray"].yMin + 0.5f), "Inspector should sit above the tray.");
            }
        }

        [UnityTest]
        public IEnumerator EverySlot_IsOnScreenAndClearOfTheHud(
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
                foreach (var slot in greenhouse.Glasshouse.Slots)
                {
                    var viewport = viewCamera.WorldToViewportPoint(greenhouse.GetSlotView(slot.Coord).transform.position + Vector3.up * 0.3f);
                    Assert.That(viewport.x, Is.InRange(0f, 1f), $"Slot {slot.Coord} is off screen at {width}x{height}.");
                    Assert.That(viewport.y, Is.InRange(0f, 1f), $"Slot {slot.Coord} is off screen at {width}x{height}.");

                    var panelPoint = new Vector2(viewport.x * panelSize.x, (1 - viewport.y) * panelSize.y);
                    Assert.That(panel.Pick(panelPoint), Is.Null, $"Slot {slot.Coord} is under the HUD at {width}x{height}.");
                }
            }
            finally
            {
                viewCamera.targetTexture = null;
                cameraTarget.Release();
            }
        }

        private BenchSlotView TapNewPlugTray(out Sim.Plants.Tray tray)
        {
            var species = nurseryRunner.Catalogue.First();
            var slot = greenhouse.Glasshouse.Slots.First(s => s.IsEmpty && s.LightFactor >= 1);
            Assert.That(greenhouse.Glasshouse.TryPlaceFreeTray(slot.Coord, species, Sim.Plants.PropagationSource.Plug, 12), Is.True);
            tray = slot.Tray;

            // A tap on a growing tray waters it and makes it the inspected slot.
            var view = greenhouse.GetSlotView(slot.Coord);
            var screen = Camera.main.WorldToScreenPoint(view.transform.position + Vector3.up * 0.3f);
            Assert.That(interaction.TryTendAt(screen), Is.True, "Tap did not hit the slot.");
            return view;
        }

        private void GrowWateredUntil(Sim.Plants.Tray tray, System.Func<bool> done)
        {
            var coord = greenhouse.Glasshouse.Slots.First(s => s.Tray == tray).Coord;
            for (var day = 0; day < 400 && !done(); day++)
            {
                greenhouse.Glasshouse.TryWater(coord);
                RunDays(1);
            }
            Assert.That(done(), Is.True, "Tray never got there.");
        }

        private static bool IsShown(VisualElement element) => !element.ClassListContains("hidden");

        [UnityTest]
        public IEnumerator InspectorActions_FollowTheTraysStage_AndPotOnPotsItOn()
        {
            var view = TapNewPlugTray(out var tray);
            yield return null;

            Assert.That(hud.InspectedSlot, Is.SameAs(view));
            Assert.That(IsShown(hud.SlotActions.Element), Is.True);
            Assert.That(IsShown(hud.SlotActions.Water), Is.True);
            Assert.That(IsShown(hud.SlotActions.PotOn), Is.False);
            Assert.That(IsShown(hud.SlotActions.SellToBuyer), Is.False);

            GrowWateredUntil(tray, () => tray.IsReadyToPotOn);
            yield return null;

            Assert.That(IsShown(hud.SlotActions.PotOn), Is.True);
            Assert.That(IsShown(hud.SlotActions.Water), Is.False, "A tray waiting to be potted on isn't growing.");

            Click(hud.SlotActions.PotOn);
            yield return null;

            Assert.That(tray.Stage, Is.EqualTo(Sim.Plants.GrowthStage.Finished));
        }

        [UnityTest]
        public IEnumerator InspectorSellButtons_AreEnabledOnlyWhenSomeoneWantsTheTray()
        {
            var view = TapNewPlugTray(out var tray);
            GrowWateredUntil(tray, () => tray.IsReadyToPotOn);
            greenhouse.Glasshouse.TryPotOn(view.Slot.Coord);
            GrowWateredUntil(tray, () => tray.IsReadyToSell);
            yield return null;

            Assert.That(IsShown(hud.SlotActions.SellToContract), Is.True);
            Assert.That(IsShown(hud.SlotActions.SellToBuyer), Is.True);
            Assert.That(hud.SlotActions.SellToContract.enabledSelf,
                Is.EqualTo(nursery.Contracts.FindBestContractFor(tray.Species, tray.QualityStars) != null));
            Assert.That(hud.SlotActions.SellToBuyer.enabledSelf,
                Is.EqualTo(nursery.Buyer.FindLineFor(tray.Species, tray.QualityStars) != null));
        }

        [UnityTest]
        public IEnumerator Bubble_ShowsDryOverADryTray_AndClearsOnceWatered()
        {
            var view = TapNewPlugTray(out var tray);
            tray.Needs.Dry(1000);
            yield return null;

            Assert.That(hud.Bubbles.ShownAlertFor(view), Is.EqualTo(SlotAlert.Dry));
            Assert.That(IsShown(hud.Bubbles.BubbleFor(view)), Is.True);
            Assert.That(hud.Bubbles.BubbleFor(view).pickingMode, Is.EqualTo(PickingMode.Ignore), "Bubbles must not swallow taps.");

            Click(hud.SlotActions.Water);
            yield return null;

            Assert.That(hud.Bubbles.ShownAlertFor(view), Is.Not.EqualTo(SlotAlert.Dry));
        }

        [UnityTest]
        public IEnumerator WishList_ShowsEachOpenLineOfTheBuyersList()
        {
            Assert.That(nursery.Buyer.WishList.Count, Is.GreaterThan(0), "The buyer visits on the first Monday.");
            Assert.That(hud.WishList.List.childCount, Is.EqualTo(nursery.Buyer.WishList.Count(l => !l.IsFilled)));
            yield break;
        }

        [UnityTest]
        public IEnumerator TopBar_ShowsTodaysOutsideTemperature()
        {
            yield return null;
            Assert.That(Q<Label>("outside-temperature").text, Is.EqualTo(HudText.Temperature(nursery.Weather.OutsideTemperature)));
        }

        private static bool Contains(Rect outer, Rect inner) =>
            inner.xMin >= outer.xMin - 0.5f && inner.yMin >= outer.yMin - 0.5f &&
            inner.xMax <= outer.xMax + 0.5f && inner.yMax <= outer.yMax + 0.5f;
    }
}
#endif
