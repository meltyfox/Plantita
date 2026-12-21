// Editor-only: loads the scene by asset path, which needs the editor's scene manager.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Game.Economy;
using Plantita.Game.Greenhouse;
using Plantita.Game.Hud;
using Plantita.Game.Hud.Drawers;
using Plantita.Game.Hud.Events;
using Plantita.Game.Hud.Ledger;
using Plantita.Game.Hud.PlantStatus;
using Plantita.Game.Plants;
using Plantita.Game.Sales;
using Plantita.Game.Upgrades;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Events;
using Plantita.Sim.Progression;
using Plantita.Sim.Sales;
using Plantita.Sim.Timing;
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
            // Most tests want room to work in; the bench slot tests put the starting block back themselves.
            greenhouse.Glasshouse.KeepOwnedBlock(99, 99);
            // Most tests want every species and both order boards; the progression tests drop back to tier 1 themselves.
            nursery.Tiers.Reach(nursery.Tiers.All.Max(t => t.Number));
            nursery.Orders.TopUp();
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

        /// <summary>A species whose young plants are on sale from the start, because it has no seed stage.</summary>
        private SpeciesDefinition YoungPlantSpecies => nurseryRunner.Catalogue.First(s =>
            s.CanPropagateFrom(Sim.Plants.PropagationSource.Plug) && !s.CanPropagateFrom(Sim.Plants.PropagationSource.Seed));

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

        [UnityTest]
        public IEnumerator Hud_ShowsTheWalletsMoneyInPounds_AndFollowsItThroughBuyingStock()
        {
            Assert.That(Q<Label>("money").text, Is.EqualTo(HudText.MoneyAmount(nursery.Wallet.Money)));

            var coord = greenhouse.Glasshouse.Slots.First(s => s.IsEmpty).Coord;
            Assert.That(greenhouse.Glasshouse.TryStartTray(coord, YoungPlantSpecies, Sim.Plants.PropagationSource.Plug),
                Is.EqualTo(SlotActionResult.TrayStarted));
            yield return null;

            Assert.That(Q<Label>("money").text, Is.EqualTo(HudText.MoneyAmount(nursery.Wallet.Money)), "After paying for plugs.");
            Assert.That(Q<Label>("money").text, Does.Not.Contain("£"), "The £ is the icon beside the figure.");
        }

        [UnityTest]
        public IEnumerator WeekLabel_ShowsTheWeekAndYear_AndTheWeekBarFillsADaySegmentAtATime()
        {
            yield return null;
            Assert.That(Q<Label>("week").text, Is.EqualTo("Wk 1 · Yr 1"));
            Assert.That(hud.WeekBar.SegmentCount, Is.EqualTo(7));

            // Into the middle of the second week's Wednesday.
            Runner.Simulation.Clock.RunTicks(9 * 12 + 6);
            // One frame for the HUD to read the sim, one for data binding to update the label.
            yield return null;
            yield return null;

            Assert.That(Q<Label>("week").text, Is.EqualTo("Wk 2 · Yr 1"));
            Assert.That(hud.WeekBar.FillOf(0), Is.EqualTo(1));
            Assert.That(hud.WeekBar.FillOf(1), Is.EqualTo(1));
            Assert.That(hud.WeekBar.FillOf(2), Is.InRange(0.01f, 0.99f), "Today fills as the day passes.");
            Assert.That(hud.WeekBar.FillOf(3), Is.EqualTo(0));
            Assert.That(hud.WeekBar.FillOf(6), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator SeasonIcon_FollowsTheCalendar()
        {
            yield return null;
            Assert.That(hud.ShownSeason, Is.EqualTo(Sim.Timing.Season.Spring));
            Assert.That(Q<GlyphIcon>("season-icon").Glyph, Is.EqualTo(Glyph.Blossom));

            RunDays(Sim.Timing.Calendar.DaysPerSeason);
            yield return null;

            Assert.That(hud.ShownSeason, Is.EqualTo(Sim.Timing.Season.Summer));
            Assert.That(Q<GlyphIcon>("season-icon").Glyph, Is.EqualTo(Glyph.Sun));
        }

        [UnityTest]
        public IEnumerator OrderBoards_ShowEveryOrder_AndBinningOneTakesItOff()
        {
            hud.SellDrawer.Open();
            yield return null;
            var supermarket = hud.SellDrawer.Page(0).Q(className: "order-list");
            var local = hud.SellDrawer.Page(1).Q(className: "order-list");
            Assert.That(supermarket.childCount, Is.EqualTo(nursery.Orders.OrdersFrom(SalesChannel.Supermarket).Count()));
            Assert.That(local.childCount, Is.EqualTo(nursery.Orders.OrdersFrom(SalesChannel.IndependentBuyer).Count()));
            Assert.That(supermarket.childCount, Is.GreaterThan(0), "The boards fill on the first morning.");

            var card = hud.SupermarketOrders.Cards.First();
            var price = card.Element.Q<Label>("price").text;
            Assert.That(price, Does.Match(@"^£[\d,]+$"), "Order prices are whole pounds.");
            Assert.That(card.Element.Q<Label>("title").text, Is.EqualTo($"{card.Order.Species.DisplayName} ×{card.Order.Quantity}"));

            Click(card.BinButton);
            yield return null;
            Assert.That(nursery.Orders.Orders, Has.No.Member(card.Order));
            Assert.That(supermarket.Children(), Has.No.Member(card.Element));
        }

        [UnityTest]
        public IEnumerator TappingADrawerButton_DoesNotTapTheSlotBehindIt()
        {
            var button = Q<Button>("buy-button");
            var overButton = UiHitTest.PanelToScreen(button.panel, button.worldBound.center);

            Assert.That(interaction.IsOverBlockingUi(overButton), Is.True);
            Assert.That(interaction.TryTapAt(overButton), Is.False);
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

            // The supermarket board starts full, so the Sell drawer is checked at its largest.
            hud.SellDrawer.Open();
            yield return null;
            yield return null;
            Assume.That(hud.SupermarketOrders.Cards.Count(), Is.GreaterThanOrEqualTo(3));

            var panelRect = hud.Root.panel.visualTree.worldBound;
            var names = new[] { "nursery-status", "sell-drawer", "drawer-buttons" };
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

            Assert.That(rects["drawer-buttons"].xMin, Is.LessThan(panelRect.width * 0.25f), "Drawer buttons sit at the bottom left.");
            Assert.That(rects["drawer-buttons"].yMax, Is.GreaterThan(panelRect.height * 0.75f), "Drawer buttons sit at the bottom left.");
            Assert.That(rects["sell-drawer"].xMin, Is.GreaterThanOrEqualTo(rects["drawer-buttons"].xMax), "Drawers open beside the buttons.");
            Assert.That(rects["sell-drawer"].xMin, Is.LessThan(panelRect.width * 0.25f), "Drawers open from the left.");
            Assert.That(rects["sell-drawer"].yMax, Is.GreaterThan(rects["drawer-buttons"].yMax - 1), "Drawers run down to the bottom.");
            if (width > height)
                Assert.That(rects["sell-drawer"].yMin, Is.LessThan(panelRect.height * 0.05f), "Landscape drawers run the full height.");
            else
                Assert.That(rects["sell-drawer"].yMin, Is.GreaterThanOrEqualTo(rects["nursery-status"].yMax), "Portrait drawers start below the status bar.");
            if (width > height)
                Assert.That(rects["nursery-status"].xMax, Is.GreaterThan(panelRect.width * 0.95f), "The status bar sits top right.");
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

            var view = greenhouse.GetSlotView(slot.Coord);
            Assert.That(interaction.TryTapAt(ScreenPointOf(view)), Is.True, "Tap did not hit the slot.");
            return view;
        }

        private static Vector2 ScreenPointOf(BenchSlotView view) =>
            Camera.main.WorldToScreenPoint(view.transform.position + Vector3.up * 0.3f);

        private Vector2 PanelPointOf(BenchSlotView view) => UiHitTest.ScreenToPanel(hud.Root.panel, ScreenPointOf(view));

        /// <summary>An empty slot that no HUD panel or popup covers, so a tap or drop can reach it.</summary>
        private BenchSlotView EmptySlotView() => greenhouse.Glasshouse.Slots
            .Where(s => s.IsFree)
            .Select(s => greenhouse.GetSlotView(s.Coord))
            .First(v => !interaction.IsOverBlockingUi(ScreenPointOf(v)));

        /// <summary>Drags one of the popup's actions from its icon onto a slot and lets go, as a press-hold-release would.</summary>
        private SlotActionResult? DragActionOnto(TrayAction action, BenchSlotView target)
        {
            var drag = hud.ActionDrag;
            drag.Begin(action, hud.PlantStatus.Element.worldBound.center);
            drag.MoveTo(PanelPointOf(target));
            return drag.Drop(PanelPointOf(target));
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

        private static void GrowTrayWatered(Sim.Plants.Tray tray, System.Func<bool> done)
        {
            for (var day = 0; day < 400 && !done(); day++)
            {
                tray.Water();
                tray.Grow(1);
            }
            Assert.That(done(), Is.True, "Tray never got there.");
        }

        private static bool IsShown(VisualElement element) => !element.ClassListContains("hidden");

        [UnityTest]
        public IEnumerator TappingATray_OpensItsPlantStatus_BesideTheTray_AndTappingAnEmptySlotClosesIt()
        {
            var view = TapNewPlugTray(out var tray);
            yield return null;
            yield return null;

            var popup = hud.PlantStatus;
            Assert.That(popup.Slot, Is.SameAs(view));
            Assert.That(IsShown(popup.Element), Is.True);
            Assert.That(popup.Title, Is.EqualTo($"{tray.Species.DisplayName} ×{tray.Count}"));
            Assert.That(popup.StatusLine, Is.EqualTo("Young plants"));
            Assert.That(popup.Element.worldBound.Contains(PanelPointOf(view)), Is.False, "The popup must not cover its tray.");
            if (PanelPointOf(view).x > popup.Element.worldBound.width + 40)
                Assert.That(popup.Element.worldBound.xMax, Is.LessThan(PanelPointOf(view).x), "With room on the left, the popup opens left of the tray.");

            interaction.TryTapAt(ScreenPointOf(EmptySlotView()));
            yield return null;

            Assert.That(popup.IsOpen, Is.False);
            Assert.That(IsShown(popup.Element), Is.False);
        }

        [UnityTest]
        public IEnumerator PlantStatus_ShowsWaterAndLight_ForTheTraysSpecies()
        {
            var view = TapNewPlugTray(out var tray);
            yield return null;

            var popup = hud.PlantStatus;
            Assert.That(popup.Water.Fill, Is.EqualTo((float)tray.Needs.WaterReserve).Within(0.01f));
            Assert.That(popup.Light.Preferred, Is.EqualTo(LightBands.PreferredBand(tray.Species)));
            Assert.That(popup.Light.Filled, Is.EqualTo(LightBands.FilledFor(tray.Needs.Conditions.Light)));
            Assert.That(popup.Temperature.IdealMin, Is.EqualTo((float)tray.Species.Temperature.ComfortMin));
            Assert.That(popup.Age.StagesReached, Is.EqualTo(2), "Young plants are the second stage.");

            tray.Needs.Dry(1000);
            yield return null;

            Assert.That(popup.Water.Fill, Is.EqualTo(0));
            Assert.That(popup.Water.OutlineColor, Is.EqualTo(hud.Palette.Urgent), "A dry plant's droplet outline turns brick red.");
        }

        [UnityTest]
        public IEnumerator DraggingWater_OutlinesTheTrayUnderIt_GreenOverATray_TerracottaOverAnEmptySlot()
        {
            var view = TapNewPlugTray(out _);
            yield return null;
            yield return null;
            var palette = hud.Palette;
            var drag = hud.ActionDrag;

            drag.Begin(TrayAction.Water, hud.PlantStatus.Element.worldBound.center);
            Assert.That(hud.PlantStatus.IsHiddenForDrag, Is.True, "The popup steps aside while dragging.");

            drag.MoveTo(PanelPointOf(view));
            Assert.That(drag.Outlined, Is.SameAs(view));
            Assert.That(view.ShowsDropOutline, Is.True);
            Assert.That(view.DropOutlineColor, Is.EqualTo(palette.EucalyptusGreen));

            var empty = EmptySlotView();
            drag.MoveTo(PanelPointOf(empty));
            Assert.That(view.ShowsDropOutline, Is.False, "Only the slot under the drag is outlined.");
            Assert.That(empty.DropOutlineColor, Is.EqualTo(palette.Terracotta));

            drag.Cancel();
            Assert.That(empty.ShowsDropOutline, Is.False);
            Assert.That(hud.PlantStatus.IsHiddenForDrag, Is.False);
            Assert.That(hud.PlantStatus.Slot, Is.SameAs(view), "Cancelling brings the popup back.");
        }

        [UnityTest]
        public IEnumerator DroppingWaterOnTheTray_WatersIt_AndDroppingItElsewhereDoesNothing()
        {
            var view = TapNewPlugTray(out var tray);
            tray.Needs.Dry(1000);
            yield return null;
            yield return null;

            Assert.That(DragActionOnto(TrayAction.Water, EmptySlotView()), Is.Null);
            Assert.That(tray.Needs.IsDry, Is.True, "Letting go over an empty slot cancels.");

            Assert.That(hud.PlantStatus.IsOpen, Is.True, "A cancelled drag puts the popup back.");

            Assert.That(DragActionOnto(TrayAction.Water, view), Is.EqualTo(SlotActionResult.Watered));
            Assert.That(tray.Needs.IsDry, Is.False);
            Assert.That(hud.PlantStatus.IsOpen, Is.False, "After a drop that worked, the popup stays shut until the next tap.");

            yield return null;
            Assert.That(hud.Bubbles.ShownAlertFor(view), Is.EqualTo(SlotAlert.None), "A freshly watered tray has nothing to warn about.");
        }

        [UnityTest]
        public IEnumerator PlantStatusActions_FollowTheTraysStage_AndDraggingPotOnPotsItOn()
        {
            var view = TapNewPlugTray(out var tray);
            yield return null;

            Assert.That(IsShown(hud.SlotActions.Water), Is.True);
            Assert.That(IsShown(hud.SlotActions.PotOn), Is.False);
            Assert.That(IsShown(hud.SlotActions.Cuttings), Is.False, "Only a mature plant gives cuttings.");

            GrowWateredUntil(tray, () => tray.IsReadyToPotOn);
            yield return null;

            Assert.That(hud.PlantStatus.StatusLine, Is.EqualTo("Ready for potting"));
            Assert.That(IsShown(hud.SlotActions.PotOn), Is.True);
            Assert.That(IsShown(hud.SlotActions.Water), Is.False, "A tray waiting to be potted on isn't growing.");

            Assert.That(DragActionOnto(TrayAction.PotOn, view), Is.EqualTo(SlotActionResult.PottedOn));
            Assert.That(tray.Stage, Is.EqualTo(Sim.Plants.GrowthStage.Finished));
        }

        [UnityTest]
        public IEnumerator Bubble_ShowsDryOverADryTray_WithATail_AndClearsOnceWatered()
        {
            var view = TapNewPlugTray(out var tray);
            tray.Needs.Dry(1000);
            yield return null;

            var bubble = hud.Bubbles.BubbleFor(view);
            Assert.That(hud.Bubbles.ShownAlertFor(view), Is.EqualTo(SlotAlert.Dry));
            Assert.That(IsShown(bubble), Is.True);
            Assert.That(bubble.pickingMode, Is.EqualTo(PickingMode.Ignore), "Bubbles must not swallow taps.");
            Assert.That(bubble.Q<BubbleTail>(), Is.Not.Null);
            Assert.That(bubble.Query<VisualElement>().Where(e => e.pickingMode != PickingMode.Ignore).ToList(), Is.Empty,
                "No part of a bubble takes taps.");

            greenhouse.Glasshouse.TryWater(view.Slot.Coord);
            yield return null;

            Assert.That(hud.Bubbles.ShownAlertFor(view), Is.Not.EqualTo(SlotAlert.Dry));
        }

        [UnityTest]
        public IEnumerator StressedMotherPlant_ShowsTheStressedBubble_AndHowFarItHasRecovered()
        {
            var species = nurseryRunner.Catalogue.First(s => s.CanPropagateFrom(Sim.Plants.PropagationSource.Cutting));
            var slot = greenhouse.Glasshouse.Slots.First(s => s.IsEmpty && s.LightFactor >= 1);
            Assert.That(greenhouse.Glasshouse.TryPlaceFreeMotherPlant(slot.Coord, species), Is.True);
            var mother = slot.Mother;
            for (var day = 0; day < 5 && !mother.IsStressed; day++)
            {
                mother.Needs.Dry(1000);
                mother.Grow(1);
            }
            Assert.That(mother.IsStressed, Is.True, "A mother left dry for days gets stressed.");
            greenhouse.Glasshouse.TryWater(slot.Coord);
            yield return null;

            var view = greenhouse.GetSlotView(slot.Coord);
            Assert.That(hud.Bubbles.ShownAlertFor(view), Is.EqualTo(SlotAlert.Stressed), "Watered again, but still stressed.");
            Assert.That(interaction.TryTapAt(ScreenPointOf(view)), Is.True);
            yield return null;
            Assert.That(hud.PlantStatus.StatusLine, Does.StartWith("Stressed: recovering"));
        }

        [UnityTest]
        public IEnumerator ReadyTray_CountsDownItsPrime_ThenShowsOvergrown()
        {
            var species = nurseryRunner.Catalogue.First();
            var slot = greenhouse.Glasshouse.Slots.First(s => s.IsEmpty && s.LightFactor >= 1);
            Assert.That(greenhouse.Glasshouse.TryPlaceFreeGrownTray(slot.Coord, species, Sim.Plants.GrowthStage.Finished, 4, 1), Is.True);
            var tray = slot.Tray;
            GrowTrayWatered(tray, () => tray.IsReadyToSell);
            var view = greenhouse.GetSlotView(slot.Coord);
            Assert.That(interaction.TryTapAt(ScreenPointOf(view)), Is.True);
            yield return null;
            Assert.That(hud.PlantStatus.StatusLine, Does.StartWith("Ready to sell, prime for"));

            tray.Grow(tray.PrimeDaysLeft + 1);
            yield return null;
            Assert.That(tray.Stage, Is.EqualTo(Sim.Plants.GrowthStage.Overgrown));
            Assert.That(hud.PlantStatus.StatusLine, Is.EqualTo("Overgrown: losing stars"));
        }

        [UnityTest]
        public IEnumerator TopBar_ShowsTodaysOutsideTemperature()
        {
            yield return null;
            Assert.That(Q<Label>("outside-temperature").text, Is.EqualTo(HudText.Temperature(nursery.Weather.OutsideTemperature)));
        }

        // ---- Buy and Sell drawers ----

        [UnityTest]
        public IEnumerator DrawerButtons_OpenTheirDrawer_TappingAgainClosesIt_AndShowACloseChevronWhileOpen()
        {
            var buy = hud.BuyDrawer;
            Assert.That(buy.IsOpen, Is.False);
            Assert.That(IsShown(buy.Element), Is.False);
            Assert.That(buy.ButtonGlyph, Is.EqualTo(Glyph.BuyStock));

            Click(buy.Button);
            yield return null;
            Assert.That(buy.IsOpen, Is.True);
            Assert.That(IsShown(buy.Element), Is.True);
            Assert.That(buy.ButtonGlyph, Is.EqualTo(Glyph.ChevronLeft));

            Click(buy.Button);
            yield return null;
            Assert.That(buy.IsOpen, Is.False);
            Assert.That(buy.ButtonGlyph, Is.EqualTo(Glyph.BuyStock));
        }

        [UnityTest]
        public IEnumerator OpeningOneDrawer_ClosesTheOtherAndThePopup_AndTappingTheGreenhouseClosesIt()
        {
            TapNewPlugTray(out _);
            yield return null;
            Assert.That(hud.PlantStatus.IsOpen, Is.True);

            hud.BuyDrawer.Open();
            Assert.That(hud.PlantStatus.IsOpen, Is.False, "A drawer replaces the popup.");

            hud.SellDrawer.Open();
            Assert.That(hud.BuyDrawer.IsOpen, Is.False);

            yield return null;
            interaction.TryTapAt(ScreenPointOf(EmptySlotView()));
            Assert.That(hud.SellDrawer.IsOpen, Is.False, "Tapping outside a drawer closes it.");
        }

        [UnityTest]
        public IEnumerator BuyCards_AreAThirdOfTheRowWide_SoShortRowsLeaveSpaceOnTheRight()
        {
            hud.BuyDrawer.Open();
            for (var i = 0; i < 20; i++)
                yield return null;

            var rows = hud.BuyDrawer.Page(0).Query(className: "buy-row__cards").ToList();
            var cards = rows.SelectMany(r => r.Children()).ToList();
            // Each card's edges snap to whole pixels, so cards of the same width can differ by up to a pixel (1.5 units at 640x480).
            var width = cards[0].worldBound.width;
            Assert.That(cards.All(c => Mathf.Abs(c.worldBound.width - width) < 2f), Is.True, "Every buy card is the same width.");

            var shortRows = rows.Where(r => r.childCount < 3).ToList();
            Assert.That(shortRows, Is.Not.Empty, "Some species can't be bought all three ways.");
            var fullRow = rows.First(r => r.childCount == 3);
            foreach (var row in shortRows)
            {
                Assert.That(row.ElementAt(0).worldBound.xMin, Is.EqualTo(fullRow.ElementAt(0).worldBound.xMin).Within(0.5f));
                Assert.That(row.ElementAt(row.childCount - 1).worldBound.xMax,
                    Is.EqualTo(fullRow.ElementAt(row.childCount - 1).worldBound.xMax).Within(0.5f), "Cards keep their place; the rest is empty.");
            }
            // Each card's edges snap to whole pixels, so three of them can land up to a couple of units off the row's edge.
            Assert.That(fullRow.ElementAt(2).worldBound.xMax, Is.EqualTo(fullRow.worldBound.xMax).Within(2f), "A full row fills the width.");
        }

        [UnityTest]
        public IEnumerator BuyDrawer_HasPlantsAndEquipmentTabs_WithTheBenchSpaceCardUnderEquipment()
        {
            greenhouse.Glasshouse.KeepOwnedBlock(2, 2);
            var buy = hud.BuyDrawer;
            buy.Open();
            yield return null;
            Assert.That(buy.Title, Is.EqualTo("Plants"));

            Click(buy.TabButton(1));
            yield return null;
            Assert.That(buy.Title, Is.EqualTo("Equipment"));
            Assert.That(IsShown(buy.Page(1)), Is.True);
            Assert.That(IsShown(buy.Page(0)), Is.False);
            Assert.That(IsShown(hud.Equipment.BenchSpaceCard), Is.True);
            Assert.That(hud.Equipment.PriceText, Is.EqualTo(HudText.Price(nursery.NextBenchSlotPrice)));

            greenhouse.Glasshouse.KeepOwnedBlock(99, 99);
            hud.Equipment.Refresh();
            Assert.That(hud.Equipment.BenchSpaceCard.ClassListContains("buy-card--owned"), Is.True, "Marked done once the whole bench is owned.");
            Assert.That(hud.Equipment.PriceText, Is.EqualTo(HudText.AllBenches));
        }

        private UpgradeDefinition UpgradeWith(Sim.Upgrades.UpgradeScope scope, int maxPrice = int.MaxValue) =>
            nurseryRunner.Upgrades.First(u => u.Scope == scope && u.Price > 0 && u.Price <= maxPrice);

        [UnityTest]
        public IEnumerator Equipment_ListsEveryUpgrade_AndTappingANurseryUpgradeShowsItsBuyButton()
        {
            hud.BuyDrawer.Open();
            Click(hud.BuyDrawer.TabButton(1));
            yield return null;

            foreach (var each in nurseryRunner.Upgrades)
                Assert.That(hud.Equipment.CardFor(each), Is.Not.Null, $"{each.DisplayName} has no card.");
            Assert.That(hud.Equipment.ShowsDetail, Is.False);

            var upgrade = UpgradeWith(Sim.Upgrades.UpgradeScope.Nursery, nursery.Wallet.Money);
            hud.Equipment.Select(upgrade);
            yield return null;
            Assert.That(hud.Equipment.ShowsDetail, Is.True);
            Assert.That(hud.Equipment.DetailText, Is.EqualTo(upgrade.Description));
            Assert.That(hud.Equipment.DetailAction.text, Is.EqualTo(HudText.BuyUpgrade(upgrade.Price, upgrade.WeeklyCost)));

            var money = nursery.Wallet.Money;
            Click(hud.Equipment.DetailAction);
            yield return null;
            Assert.That(nursery.Upgrades.Owns(upgrade), Is.True);
            Assert.That(nursery.Wallet.Money, Is.EqualTo(money - upgrade.Price));
            Assert.That(hud.Equipment.PriceTextFor(upgrade), Is.EqualTo(HudText.Owned));
            Assert.That(IsShown(hud.Equipment.DetailAction), Is.False, "Nothing more to do with an owned upgrade.");
        }

        [UnityTest]
        public IEnumerator DraggingABenchUpgradeOntoASlot_FitsItToThatWholeBench_AndShowsItThere()
        {
            nursery.Wallet.Earn(1_000_000);
            var upgrade = nurseryRunner.Upgrades.First(u => u.Scope == Sim.Upgrades.UpgradeScope.Bench &&
                u.Modifiers.Any(m => m.Effect == Sim.Upgrades.UpgradeEffect.Warmth));
            hud.BuyDrawer.Open();
            Click(hud.BuyDrawer.TabButton(1));
            yield return null;

            var target = greenhouse.GetSlotView(new SlotCoord(2, 1));
            var drop = new BenchUpgradeDrop(upgrade, nursery);
            hud.TrayDrag.Begin(drop, Vector2.zero);
            Assert.That(greenhouse.SlotViews.Count(v => v.ShowsDropOutline), Is.EqualTo(greenhouse.Width * greenhouse.Depth),
                "Every bench without it is hinted.");
            Assert.That(hud.TrayDrag.Drop(PanelPointOf(target)), Is.EqualTo(SlotActionResult.UpgradeFitted));
            yield return null;

            Assert.That(nursery.Upgrades.IsFitted(upgrade, 1), Is.True);
            Assert.That(nursery.Upgrades.IsFitted(upgrade, 0), Is.False);
            Assert.That(hud.ToastText, Is.EqualTo(HudText.UpgradeFitted(upgrade.DisplayName)));
            for (var x = 0; x < greenhouse.Width; x++)
            {
                Assert.That(greenhouse.Equipment.CountOn(greenhouse.GetSlotView(new SlotCoord(x, 1))), Is.GreaterThan(0));
                Assert.That(greenhouse.Equipment.CountOn(greenhouse.GetSlotView(new SlotCoord(x, 0))), Is.EqualTo(0));
            }

            hud.TrayDrag.Begin(new BenchUpgradeDrop(upgrade, nursery), Vector2.zero);
            Assert.That(greenhouse.GetSlotView(new SlotCoord(0, 1)).ShowsDropOutline, Is.False, "A bench that has it isn't hinted.");
            hud.TrayDrag.Cancel();
        }

        [UnityTest]
        public IEnumerator EquipmentTab_FitsOnScreen_WithItsDetailShowing(
            [Values(1920, 1080)] int width)
        {
            var height = width == 1080 ? 1920 : 1080;
            yield return SimulateScreen(width, height);
            hud.BuyDrawer.Open();
            Click(hud.BuyDrawer.TabButton(1));
            hud.Equipment.Select(UpgradeWith(Sim.Upgrades.UpgradeScope.Nursery));
            yield return null;
            yield return null;

            var drawer = Q<VisualElement>("buy-drawer").worldBound;
            var detail = Q<VisualElement>("equipment-detail").worldBound;
            Assert.That(detail.height, Is.GreaterThan(0));
            Assert.That(Contains(drawer, detail), Is.True, $"The detail {detail} spills out of the drawer {drawer}.");
            Assert.That(Q<VisualElement>("equipment-list").worldBound.height, Is.GreaterThan(100), "The cards keep room to scroll.");
        }

        [UnityTest]
        public IEnumerator DraggingBenchSpaceOntoAnUnownedSlot_BuysIt_WhileOwnedSlotsAndStockOnUnownedSlotsAreRefused()
        {
            var glasshouse = greenhouse.Glasshouse;
            glasshouse.KeepOwnedBlock(2, 2);
            var unowned = greenhouse.SlotViews.First(v => !v.Slot.IsOwned && !interaction.IsOverBlockingUi(ScreenPointOf(v)));
            var owned = greenhouse.SlotViews.First(v => v.Slot.IsFree && !interaction.IsOverBlockingUi(ScreenPointOf(v)));
            var palette = hud.Palette;
            yield return null;

            var stock = new StockDrop(YoungPlantSpecies, StockKind.Plug, nursery);
            hud.TrayDrag.Begin(stock, Vector2.zero);
            hud.TrayDrag.MoveTo(PanelPointOf(unowned));
            Assert.That(unowned.DropOutlineColor, Is.EqualTo(palette.Terracotta), "Plants can't go in a slot the nursery doesn't own.");
            hud.TrayDrag.Cancel();

            var price = nursery.NextBenchSlotPrice;
            var money = nursery.Wallet.Money;
            var space = new BenchSpaceDrop(nursery);
            hud.TrayDrag.Begin(space, Vector2.zero);
            var others = greenhouse.SlotViews.Where(v => v != unowned).ToList();
            Assert.That(others.Where(v => !v.Slot.IsOwned).All(v => v.ShowsDropOutline && v.DropOutlineColor == palette.TenderSpringShoot), Is.True,
                "Every space that can be bought is hinted while bench space is dragged.");
            Assert.That(others.Where(v => v.Slot.IsOwned).Any(v => v.ShowsDropOutline), Is.False);
            hud.TrayDrag.MoveTo(PanelPointOf(owned));
            Assert.That(owned.DropOutlineColor, Is.EqualTo(palette.Terracotta), "An owned slot can't be bought again.");
            hud.TrayDrag.MoveTo(PanelPointOf(unowned));
            Assert.That(unowned.DropOutlineColor, Is.EqualTo(palette.EucalyptusGreen));
            hud.TrayDrag.MoveTo(PanelPointOf(owned));
            Assert.That(unowned.DropOutlineColor, Is.EqualTo(palette.TenderSpringShoot), "Leaving a hinted space puts its hint back.");
            Assert.That(hud.TrayDrag.Drop(PanelPointOf(unowned)), Is.EqualTo(SlotActionResult.SlotBought));
            yield return null;
            Assert.That(greenhouse.SlotViews.Any(v => v.ShowsDropOutline), Is.False, "Hints go when the drag ends.");

            Assert.That(unowned.Slot.IsOwned, Is.True);
            Assert.That(unowned.ShowsOwned, Is.True);
            Assert.That(nursery.Wallet.Money, Is.EqualTo(money - price));
            hud.Equipment.Refresh();
            Assert.That(hud.Equipment.PriceText, Is.EqualTo(HudText.Price(nursery.NextBenchSlotPrice)));
            Assert.That(nursery.NextBenchSlotPrice, Is.GreaterThan(price));
        }

        [UnityTest]
        public IEnumerator BuyDrawer_ListsSpeciesByTierThenPrice_WithACardForEachWayToBuyIt()
        {
            hud.BuyDrawer.Open();
            yield return null;

            var order = hud.BuyPlants.RowOrder.ToList();
            Assert.That(order, Is.EquivalentTo(nurseryRunner.Catalogue));
            Assert.That(order, Is.EqualTo(BuyDrawerView.SortForSale(nurseryRunner.Catalogue).ToList()));
            for (var i = 1; i < order.Count; i++)
                Assert.That(order[i].Tier, Is.GreaterThanOrEqualTo(order[i - 1].Tier), "Lowest tier first.");

            foreach (var species in nurseryRunner.Catalogue)
            {
                Assert.That(hud.BuyPlants.CardFor(species, StockKind.Seed) != null, Is.EqualTo(species.CanPropagateFrom(Sim.Plants.PropagationSource.Seed)), species.name);
                Assert.That(hud.BuyPlants.CardFor(species, StockKind.MotherPlant) != null, Is.EqualTo(species.CanPropagateFrom(Sim.Plants.PropagationSource.Cutting)), species.name);
            }
        }

        [UnityTest]
        public IEnumerator BuyDrawer_LocksYoungPlantsOfSeedSpecies_AndMaturePlants_UntilThePlayerHasGrownThem()
        {
            var seedSpecies = nurseryRunner.Catalogue.First(s => s.CanPropagateFrom(Sim.Plants.PropagationSource.Seed) && s.CanPropagateFrom(Sim.Plants.PropagationSource.Plug));
            var noSeed = YoungPlantSpecies;
            var withCuttings = nurseryRunner.Catalogue.First(s => s.CanPropagateFrom(Sim.Plants.PropagationSource.Cutting));
            hud.BuyDrawer.Open();
            yield return null;

            Assert.That(BuyDrawerView.IsLocked(hud.BuyPlants.CardFor(seedSpecies, StockKind.Plug)), Is.True);
            Assert.That(BuyDrawerView.IsLocked(hud.BuyPlants.CardFor(noSeed, StockKind.Plug)), Is.False);
            Assert.That(BuyDrawerView.IsLocked(hud.BuyPlants.CardFor(seedSpecies, StockKind.Seed)), Is.False);
            Assert.That(BuyDrawerView.IsLocked(hud.BuyPlants.CardFor(withCuttings, StockKind.MotherPlant)), Is.True);

            nursery.Unlocks.RecordGrown(seedSpecies, Sim.Plants.GrowthStage.Liner);
            nursery.Unlocks.RecordGrown(withCuttings, Sim.Plants.GrowthStage.Finished);
            yield return null;

            Assert.That(BuyDrawerView.IsLocked(hud.BuyPlants.CardFor(seedSpecies, StockKind.Plug)), Is.False);
            Assert.That(BuyDrawerView.IsLocked(hud.BuyPlants.CardFor(withCuttings, StockKind.MotherPlant)), Is.False);
        }

        [UnityTest]
        public IEnumerator DraggingStockOntoAnEmptySlot_BuysIt_AndClosesTheDrawer_WhileALockedCardCantBeDropped()
        {
            hud.BuyDrawer.Open();
            yield return null;
            var empty = EmptySlotView();
            var money = nursery.Wallet.Money;

            var locked = new StockDrop(YoungPlantSpecies, StockKind.MotherPlant, nursery);
            hud.TrayDrag.Begin(locked, Vector2.zero);
            Assert.That(hud.BuyDrawer.IsHiddenForDrag, Is.True, "The drawer steps aside while dragging.");
            hud.TrayDrag.MoveTo(PanelPointOf(empty));
            Assert.That(empty.DropOutlineColor, Is.EqualTo(hud.Palette.Terracotta), "Mature plants aren't unlocked yet.");
            Assert.That(hud.TrayDrag.Drop(PanelPointOf(empty)), Is.Null);
            Assert.That(empty.Slot.IsEmpty, Is.True);
            Assert.That(hud.BuyDrawer.IsOpen && !hud.BuyDrawer.IsHiddenForDrag, Is.True, "A cancelled drag puts the drawer back.");

            var young = new StockDrop(YoungPlantSpecies, StockKind.Plug, nursery);
            hud.TrayDrag.Begin(young, Vector2.zero);
            hud.TrayDrag.MoveTo(PanelPointOf(empty));
            Assert.That(empty.DropOutlineColor, Is.EqualTo(hud.Palette.EucalyptusGreen));
            Assert.That(hud.TrayDrag.Drop(PanelPointOf(empty)), Is.EqualTo(SlotActionResult.TrayStarted));

            Assert.That(empty.Slot.Tray.Species, Is.SameAs(YoungPlantSpecies));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(money - StockDrop.CostFor(YoungPlantSpecies, StockKind.Plug)));
            Assert.That(hud.BuyDrawer.IsOpen, Is.False, "Buying closes the drawer.");
        }

        [UnityTest]
        public IEnumerator SellDrawer_HasSupermarketLocalMarketStockRoomAndMyShopTabs_WithMyShopLocked()
        {
            var sell = hud.SellDrawer;
            sell.Open();
            yield return null;

            Assert.That(sell.Title, Is.EqualTo("Supermarkets"));
            Assert.That(sell.Page(0).Q(className: "order-list"), Is.Not.Null);
            Assert.That(sell.Page(1).Q(className: "order-list"), Is.Not.Null);

            Click(sell.TabButton(2));
            yield return null;
            Assert.That(sell.Title, Is.EqualTo("Market"));

            Click(sell.TabButton(3));
            yield return null;
            Assert.That(sell.Title, Is.EqualTo("Stock room"));

            Click(sell.TabButton(4));
            yield return null;
            Assert.That(sell.Title, Is.EqualTo("My shop"));
            Assert.That(hud.PlantShop.IsLocked, Is.True);
            Assert.That(sell.Page(4).Q<GlyphIcon>().Glyph, Is.EqualTo(Glyph.Lock));
        }

        [UnityTest]
        public IEnumerator AnOrder_SaysWhatsMissing_ThenLightsUpWhenReadyTraysCanFillIt_AndSellPaysForIt()
        {
            foreach (var existing in nursery.Orders.Orders.ToList())
                nursery.Orders.Bin(existing);
            var slot = greenhouse.Glasshouse.Slots.First(s => s.IsFree && s.LightFactor >= 1);
            Assert.That(greenhouse.Glasshouse.TryPlaceFreeTray(slot.Coord, YoungPlantSpecies, Sim.Plants.PropagationSource.Plug, 8), Is.True);
            var tray = slot.Tray;
            var early = new Order(499, SalesChannel.IndependentBuyer, YoungPlantSpecies, 5, 1, 1000);
            nursery.Orders.Post(early);
            hud.SellDrawer.Open();
            hud.SellDrawer.SelectTab(1);
            yield return null;
            var earlyCard = hud.LocalShopOrders.Cards.Single();
            Assert.That(earlyCard.StatusText, Is.EqualTo("5 more needed"), "A growing tray doesn't count.");
            Assert.That(earlyCard.SellButton.enabledSelf, Is.False);
            Assert.That(hud.ShowsOrderReady, Is.False);
            nursery.Orders.Bin(early);

            // The tray grows on its own rather than through the sim clock, so the week doesn't turn over meanwhile.
            GrowTrayWatered(tray, () => tray.IsReadyToPotOn);
            greenhouse.Glasshouse.TryPotOn(slot.Coord);
            GrowTrayWatered(tray, () => tray.IsReadyToSell);
            var ready = tray.Count;
            var wanted = ready + 1;
            var order = new Order(500, SalesChannel.IndependentBuyer, YoungPlantSpecies, wanted, 1, 4000);
            nursery.Orders.Post(order);
            yield return null;
            var card = hud.LocalShopOrders.Cards.Single();
            Assert.That(card.StatusText, Is.EqualTo("1 more needed"));
            Assert.That(card.SellButton.enabledSelf, Is.False);

            var second = greenhouse.Glasshouse.Slots.First(s => s.IsFree);
            Assert.That(greenhouse.Glasshouse.TryPlaceFreeTray(second.Coord, YoungPlantSpecies, Sim.Plants.PropagationSource.Plug, 8), Is.True);
            var other = second.Tray;
            GrowTrayWatered(other, () => other.IsReadyToPotOn);
            greenhouse.Glasshouse.TryPotOn(second.Coord);
            GrowTrayWatered(other, () => other.IsReadyToSell);
            yield return null;

            Assert.That(card.StatusText, Is.EqualTo("Ready"));
            Assert.That(card.SellButton.enabledSelf, Is.True);
            Assert.That(hud.ShowsOrderReady, Is.True, "The Sell button gets a badge.");
            hud.SellDrawer.Close();
            yield return null;
            Assert.That(hud.OrderBoardBubble.ClassListContains("hidden"), Is.False, "The board outside shows the ready bubble.");
            hud.SellDrawer.Open();
            yield return null;

            var money = nursery.Wallet.Money;
            var otherReady = other.Count;
            Click(card.SellButton);
            yield return null;

            Assert.That(nursery.Wallet.Money, Is.EqualTo(money + 4000));
            Assert.That(nursery.Orders.Orders, Has.No.Member(order));
            Assert.That((slot.Tray?.Count ?? 0) + (second.Tray?.Count ?? 0), Is.EqualTo(ready + otherReady - wanted), "Exactly the order's plants are taken.");
            Assert.That(hud.ToastText, Does.StartWith($"Sold {wanted} {YoungPlantSpecies.DisplayName}"));
            Assert.That(hud.ShowsOrderReady, Is.False);
        }

        [UnityTest]
        public IEnumerator Market_SellsAReadyTrayUpToTheWeeksAllowance_AndRaisesCustomerReputation()
        {
            var slot = greenhouse.Glasshouse.Slots.First(s => s.IsFree && s.LightFactor >= 1);
            Assert.That(greenhouse.Glasshouse.TryPlaceFreeTray(slot.Coord, YoungPlantSpecies, Sim.Plants.PropagationSource.Plug, 8), Is.True);
            var tray = slot.Tray;
            GrowTrayWatered(tray, () => tray.IsReadyToPotOn);
            greenhouse.Glasshouse.TryPotOn(slot.Coord);
            GrowTrayWatered(tray, () => tray.IsReadyToSell);

            hud.SellDrawer.Open();
            hud.SellDrawer.SelectTab(2);
            yield return null;

            var allowance = nursery.Market.PlantsLeft;
            Assume.That(allowance, Is.GreaterThan(0));
            Assert.That(hud.Market.HeaderText, Does.Contain(allowance.ToString()));
            Assert.That(hud.Market.CardCount, Is.EqualTo(1));

            var before = tray.Count;
            var selling = System.Math.Min(before, allowance);
            var price = nursery.Market.PriceFor(tray, selling);
            var money = nursery.Wallet.Balance;
            var customers = nursery.Reputation[Sim.Economy.ReputationTrack.Customer];
            Click(hud.Market.SellButtonFor(slot.Coord));
            yield return null;

            Assert.That(nursery.Wallet.Balance, Is.EqualTo(money + price));
            Assert.That(nursery.Market.PlantsLeft, Is.EqualTo(allowance - selling));
            Assert.That(slot.Tray?.Count ?? 0, Is.EqualTo(before - selling));
            Assert.That(nursery.Reputation[Sim.Economy.ReputationTrack.Customer], Is.GreaterThan(customers));
            Assert.That(hud.ToastText, Does.StartWith($"Sold {selling} {YoungPlantSpecies.DisplayName}"));
        }

        [UnityTest]
        public IEnumerator NurseryDrawer_AtTheFirstTier_ListsTheNextTiersRequirements_AndLocksLaterSpecies()
        {
            nursery.Tiers.Reach(1);
            hud.NurseryDrawer.Open();
            yield return null;

            Assert.That(hud.Progress.TierText, Does.Contain(nursery.Tiers.Current.DisplayName));
            Assert.That(hud.Progress.NextText, Does.Contain(nursery.Tiers.Next.DisplayName));
            Assert.That(hud.Progress.ChecklistCount, Is.EqualTo(nursery.Tiers.Next.Requirements.Count));
            Assert.That(hud.Progress.MetCount, Is.EqualTo(nursery.Tiers.Next.Requirements.Count(r => r.IsMet(nursery))));
            foreach (Sim.Economy.ReputationTrack track in System.Enum.GetValues(typeof(Sim.Economy.ReputationTrack)))
                Assert.That(hud.Progress.ReputationText(track), Is.Not.Empty);

            Assert.That(nursery.Supplier.IsTierAllowed(YoungPlantSpecies), Is.EqualTo(YoungPlantSpecies.Tier <= 1));
            Assert.That(nursery.Tiers.SupermarketsOpen, Is.False);
            Assert.That(hud.SupermarketsEmptyText, Does.Contain(nursery.Tiers.Find(2).DisplayName));

            hud.SellDrawer.Open();
            yield return null;
            Assert.That(hud.NurseryDrawer.IsOpen, Is.False, "Only one drawer is open at a time.");
        }

        private Game.Events.EventDefinition EventAsset(string id) => nurseryRunner.Events.First(e => e.Id == id);

        [UnityTest]
        public IEnumerator AlertStack_ShowsAnIconCardPerEvent_NewestOnTop_WithARingThatEmpties()
        {
            var donation = EventAsset("break-up-donation");
            var boiler = EventAsset("boiler-breakdown");
            nursery.Events.Offer(donation);
            var newest = nursery.Events.Offer(boiler);
            yield return null;

            Assert.That(hud.AlertStack.Cards.Count, Is.EqualTo(2));
            var top = hud.AlertStack.Cards[0];
            Assert.That(top.Event, Is.SameAs(newest), "New cards go on top.");
            Assert.That(top.Icon, Is.EqualTo(boiler.Icon));
            Assert.That(top.ShowsRing, Is.True);
            Assert.That(top.TimeLeft, Is.EqualTo(1).Within(0.05f));
            Assert.That(top.ClassListContains("alert-card--bad"), Is.True);

            Runner.Simulation.Clock.RunTicks(boiler.TimeoutDays * 12 * 3 / 4);
            yield return null;
            Assert.That(top.TimeLeft, Is.EqualTo(0.25f).Within(0.05f));

            hud.AlertStack.Refresh(10.1f);
            Assert.That(top.ClassListContains(AlertCard.JiggleClass), Is.True, "Under a third left, it jiggles.");
            hud.AlertStack.Refresh(10.6f);
            Assert.That(top.ClassListContains(AlertCard.JiggleClass), Is.False, "Once a second, not all the time.");
        }

        [UnityTest]
        public IEnumerator TappingAnAlertCard_OpensItsStory_Paused_AndClaimingPlacesTheTrays()
        {
            var clock = Runner.Simulation.Clock;
            clock.Speed = SimSpeed.Normal;
            var offered = nursery.Events.Offer(EventAsset("break-up-donation"));
            yield return null;
            var card = hud.AlertStack.CardFor(offered);
            var empty = nursery.Glasshouse.CountEmptySlots();

            Click(card);
            yield return null;
            Assert.That(hud.EventPopup.IsOpen, Is.True);
            Assert.That(hud.EventPopup.TitleText, Is.EqualTo(offered.Definition.DisplayName));
            Assert.That(hud.EventPopup.StoryText, Is.EqualTo(offered.Definition.Story));
            Assert.That(hud.EventPopup.ChoiceButtons.Count, Is.EqualTo(offered.Definition.Choices.Count));
            Assert.That(IsShown(hud.EventPopup.NotNowButton), Is.True);
            Assert.That(clock.Speed, Is.EqualTo(SimSpeed.Paused));

            Click(hud.EventPopup.NotNowButton);
            yield return null;
            Assert.That(hud.EventPopup.IsOpen, Is.False);
            Assert.That(clock.Speed, Is.EqualTo(SimSpeed.Normal));
            Assert.That(offered.IsOpen, Is.True, "Not now leaves it in the stack.");

            Click(card);
            yield return null;
            Click(hud.EventPopup.ChoiceButtons[0]);
            yield return null;

            Assert.That(offered.State, Is.EqualTo(ActiveEventState.Chosen));
            Assert.That(nursery.Glasshouse.CountEmptySlots(), Is.EqualTo(empty - offered.SlotsNeeded(0)));
            Assert.That(hud.EventPopup.IsOpen, Is.False);
            Assert.That(clock.Speed, Is.EqualTo(SimSpeed.Normal));
            Assert.That(card.ClassListContains(AlertCard.DoneClass), Is.True, "The card fills green with a tick.");

            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(hud.AlertStack.Cards, Has.No.Member(card), "Then it fades away.");
            Assert.That(card.parent, Is.Null);
        }

        [UnityTest]
        public IEnumerator AWarning_HasNoRing_AndOneGotItButton()
        {
            var offered = nursery.Events.Offer(EventAsset("frost-warning"));
            yield return null;
            var card = hud.AlertStack.CardFor(offered);
            Assert.That(card.ShowsRing, Is.False);

            Click(card);
            yield return null;
            Assert.That(hud.EventPopup.ChoiceButtons.Count, Is.EqualTo(1));
            Assert.That(hud.EventPopup.ChoiceButtons[0].Q<Label>().text, Is.EqualTo(HudText.EventGotIt));
            Assert.That(IsShown(hud.EventPopup.NotNowButton), Is.False);

            Click(hud.EventPopup.ChoiceButtons[0]);
            yield return null;
            Assert.That(offered.State, Is.EqualTo(ActiveEventState.Acknowledged));
        }

        [UnityTest]
        public IEnumerator AnEventChoice_YouCantAffordOrFit_IsGreyedOut_WithTheReason()
        {
            nursery.Wallet.Charge(nursery.Wallet.Money, Sim.Economy.MoneyReason.Other);
            var boiler = nursery.Events.Offer(EventAsset("boiler-breakdown"));
            hud.EventPopup.Open(boiler, Glyph.Boiler);
            yield return null;
            var repair = hud.EventPopup.ChoiceButtons[0];
            Assert.That(repair.enabledSelf, Is.False);
            Assert.That(repair.Q<Label>(className: "event-choice__detail").text, Does.Contain("Not enough money"));
            Assert.That(hud.EventPopup.ChoiceButtons[1].enabledSelf, Is.True, "Going without is always possible.");
            hud.EventPopup.Close();

            foreach (var slot in nursery.Glasshouse.Slots.Where(s => s.IsFree).ToList())
                greenhouse.Glasshouse.TryPlaceFreeTray(slot.Coord, YoungPlantSpecies, Sim.Plants.PropagationSource.Plug, 1);
            var donation = nursery.Events.Offer(EventAsset("break-up-donation"));
            hud.EventPopup.Open(donation, Glyph.Heart);
            yield return null;
            Assert.That(hud.EventPopup.ChoiceButtons[0].enabledSelf, Is.False);
            Assert.That(hud.EventPopup.ChoiceButtons[0].Q<Label>(className: "event-choice__detail").text, Does.Contain(HudText.EventNoRoom));
            hud.EventPopup.Close();
        }

        [UnityTest]
        public IEnumerator AlertStack_ShowsSixCards_ThenAMoreTab()
        {
            var frost = EventAsset("frost-warning");
            for (var i = 0; i < AlertStackView.MostShown + 2; i++)
                nursery.Events.Offer(frost);
            yield return null;

            Assert.That(hud.AlertStack.Cards.Count(IsShown), Is.EqualTo(AlertStackView.MostShown));
            Assert.That(hud.AlertStack.MoreText, Is.EqualTo("+2"));
        }

        [UnityTest]
        public IEnumerator AlertStack_SitsAtTheRightEdge_OnScreen([Values(1920, 1080)] int width)
        {
            var height = width == 1920 ? 1080 : 1920;
            yield return SimulateScreen(width, height);
            for (var i = 0; i < AlertStackView.MostShown; i++)
                nursery.Events.Offer(EventAsset("frost-warning"));
            yield return null;
            yield return null;

            var panelRect = hud.Root.panel.visualTree.worldBound;
            foreach (var card in hud.AlertStack.Cards)
            {
                var rect = card.worldBound;
                Assert.That(rect.xMax, Is.LessThanOrEqualTo(panelRect.xMax + 0.5f));
                Assert.That(rect.yMax, Is.LessThanOrEqualTo(panelRect.yMax + 0.5f));
                Assert.That(rect.xMin, Is.GreaterThan(panelRect.width * 0.8f), "The stack runs down the right edge.");
                Assert.That(rect.Overlaps(Q<VisualElement>("nursery-status").worldBound), Is.False, "Cards stay clear of the top bar.");
            }
        }

        [UnityTest]
        public IEnumerator MeetingTheNextTier_PromotesTheNursery_WithAPopupThatPausesUntilClosed()
        {
            nursery.Tiers.Reach(1);
            var clock = Runner.Simulation.Clock;
            clock.Speed = SimSpeed.Normal;
            nursery.Wallet.Earn(1_000_000);
            nursery.Reputation.Change(Sim.Economy.ReputationTrack.Customer, 100);
            nursery.Reputation.Change(Sim.Economy.ReputationTrack.Independent, 100);
            nursery.Reputation.Change(Sim.Economy.ReputationTrack.Supplier, 100);
            var insulation = nurseryRunner.Upgrades.First(u => u.Id == "insulation");
            Assert.That(nursery.Upgrades.TryBuy(insulation), Is.EqualTo(Sim.Upgrades.UpgradePurchase.Bought));

            nursery.Tiers.Check(nursery);
            yield return null;

            Assert.That(nursery.Tiers.CurrentNumber, Is.EqualTo(2));
            Assert.That(nursery.Tiers.SupermarketsOpen, Is.True);
            Assert.That(hud.Promotion.IsOpen, Is.True);
            Assert.That(hud.Promotion.TitleText, Does.Contain(nursery.Tiers.Current.DisplayName));
            Assert.That(clock.Speed, Is.EqualTo(SimSpeed.Paused));
            Assert.That(Q<Button>("speed-pause").ClassListContains("speed-button--selected"), Is.True, "The top bar shows the pause.");
            Assert.That(hud.Promotion.Lines, Has.Member(HudText.NowSupermarketsHeading), "Supermarkets get a heading of their own.");

            Click(hud.Promotion.Button);
            yield return null;
            Assert.That(hud.Promotion.IsOpen, Is.False);
            Assert.That(clock.Speed, Is.EqualTo(SimSpeed.Normal));
        }

        // ---- Stock room and plant shop ----

        private BenchSlotView ReadyTrayView()
        {
            var species = nurseryRunner.Catalogue.First();
            var slot = greenhouse.Glasshouse.Slots.First(s => s.IsEmpty && s.LightFactor >= 1);
            Assert.That(greenhouse.Glasshouse.TryPlaceFreeGrownTray(slot.Coord, species, Sim.Plants.GrowthStage.Finished, 4, 1), Is.True);
            var tray = slot.Tray;
            GrowTrayWatered(tray, () => tray.IsReadyToSell);
            return greenhouse.GetSlotView(slot.Coord);
        }

        [UnityTest]
        public IEnumerator ReadyTrayCard_ToStock_MovesTheTrayIntoTheStockRoomPage()
        {
            var view = ReadyTrayView();
            var tray = view.Slot.Tray;
            Assert.That(interaction.TryTapAt(ScreenPointOf(view)), Is.True);
            yield return null;

            Assert.That(IsShown(hud.SlotActions.ToStock), Is.True);
            Assert.That(IsShown(hud.SlotActions.ToShop), Is.False, "No shop yet.");
            Click(hud.SlotActions.ToStock);
            yield return null;

            Assert.That(view.Slot.IsEmpty, Is.True);
            Assert.That(nursery.StockRoom.Trays, Has.Member(tray));
            Assert.That(hud.PlantStatus.IsOpen, Is.False);

            hud.SellDrawer.Open();
            hud.SellDrawer.SelectTab(3);
            yield return null;
            Assert.That(hud.StockRoom.Trays.Count, Is.EqualTo(1));
            Assert.That(hud.StockRoom.Trays.DetailFor(tray), Does.StartWith("Prime for"));
        }

        [UnityTest]
        public IEnumerator BuyingTheShop_UnlocksMyShop_TraysMoveOntoItsShelves_AndItCanBeMothballed()
        {
            nursery.Wallet.Earn(1_000_000);
            var shopUpgrade = nurseryRunner.Upgrades.First(u => u.Id == "plant-shop");
            Assert.That(nursery.Upgrades.TryBuy(shopUpgrade), Is.EqualTo(Sim.Upgrades.UpgradePurchase.Bought));
            var view = ReadyTrayView();
            var tray = view.Slot.Tray;
            Assert.That(nursery.TryMoveToStockRoom(view.Slot.Coord), Is.EqualTo(Sim.Rooms.RoomMove.Moved));

            hud.SellDrawer.Open();
            hud.SellDrawer.SelectTab(3);
            yield return null;
            Click(hud.StockRoom.Trays.ButtonFor(tray));
            yield return null;
            Assert.That(nursery.Shop.Shelves.Trays, Has.Member(tray));

            hud.SellDrawer.SelectTab(4);
            yield return null;
            Assert.That(hud.PlantShop.IsLocked, Is.False);
            Assert.That(hud.PlantShop.Shelves.Count, Is.EqualTo(1));
            Assert.That(hud.PlantShop.Shelves.DetailFor(tray), Does.EndWith("each"));

            Click(hud.PlantShop.MothballButton);
            yield return null;
            Assert.That(nursery.Shop.IsMothballed, Is.True);
            Assert.That(hud.PlantShop.StatusText, Is.EqualTo(HudText.ShopMothballed));
            Click(hud.PlantShop.MothballButton);
            yield return null;
            Assert.That(nursery.Shop.IsTrading, Is.True);
        }

        private static Game.Rooms.RoomView Room(Game.Rooms.RoomKind kind) =>
            Object.FindObjectsByType<Game.Rooms.RoomView>(FindObjectsSortMode.None).First(r => r.Kind == kind);

        private GreenhouseCameraFit CameraFit => interaction.ViewCamera.GetComponent<GreenhouseCameraFit>();

        private IEnumerator WaitForPan()
        {
            // By real time: frames in a batch-mode test run can be far shorter than the glide.
            var giveUpAt = Time.unscaledTime + 3f;
            while (CameraFit.IsPanning && Time.unscaledTime < giveUpAt)
                yield return null;
            Assert.That(CameraFit.IsPanning, Is.False, "The camera never finished its pan.");
        }

        private Vector3 RoomCentreOnScreen(Game.Rooms.RoomKind kind) =>
            interaction.ViewCamera.WorldToScreenPoint(Room(kind).GetComponent<Collider>().bounds.center);

        [UnityTest]
        public IEnumerator TappingARoom_PansToIt_AndTappingItAgainOpensItsPage()
        {
            foreach (Game.Rooms.RoomKind kind in System.Enum.GetValues(typeof(Game.Rooms.RoomKind)))
            {
                var view = Game.Rooms.RoomNavigator.ViewOf(kind);
                // Most of the way from the glasshouse, so the room is on screen but not yet centred.
                CameraFit.SnapTo(Vector3.Lerp(hud.Navigator.PointOf(Game.Rooms.NurseryView.Glasshouse), hud.Navigator.PointOf(view), 0.6f));
                var screen = RoomCentreOnScreen(kind);
                Assert.That(screen.z > 0 && screen.x > 0 && screen.x < Screen.width && screen.y > 0 && screen.y < Screen.height,
                    Is.True, $"The {kind} isn't on screen on the way there.");

                Assert.That(interaction.TryTapAt(screen), Is.True, $"Tap did not hit the {kind}.");
                yield return null;
                Assert.That(hud.Navigator.Current, Is.EqualTo(view));
                Assert.That(CameraFit.TargetFocus, Is.EqualTo(hud.Navigator.PointOf(view)));
                Assert.That(hud.SellDrawer.IsOpen, Is.False, "The first tap only pans.");
                yield return WaitForPan();

                Assert.That(interaction.TryTapAt(RoomCentreOnScreen(kind)), Is.True, $"Tap did not hit the centred {kind}.");
                yield return null;
                Assert.That(hud.SellDrawer.IsOpen, Is.True);
                Assert.That(hud.SellDrawer.Title, Is.EqualTo(kind == Game.Rooms.RoomKind.StockRoom ? "Stock room" : "My shop"));
                hud.SellDrawer.Close();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator RoomButtons_PanTheCamera_AndTheShopButtonAppearsOnceBought()
        {
            yield return null;
            var bar = hud.RoomBar;
            Assert.That(bar.IsShown, Is.True, "The stock room has shelves from the start.");
            Assert.That(bar.StockRoomButton.ClassListContains("hidden"), Is.False);
            Assert.That(bar.ShopButton.ClassListContains("hidden"), Is.True, "No shop button before the shop is bought.");
            Assert.That(bar.GlasshouseButton.ClassListContains("room-button--selected"), Is.True);

            Click(bar.StockRoomButton);
            yield return WaitForPan();
            Assert.That(hud.Navigator.Current, Is.EqualTo(Game.Rooms.NurseryView.StockRoom));
            Assert.That(bar.StockRoomButton.ClassListContains("room-button--selected"), Is.True);
            var centre = RoomCentreOnScreen(Game.Rooms.RoomKind.StockRoom);
            Assert.That(Mathf.Abs(centre.x - Screen.width * 0.5f), Is.LessThan(Screen.width * 0.1f), "The stock room should be centred across the screen.");

            nursery.Wallet.Earn(1_000_000);
            Assert.That(nursery.Upgrades.TryBuy(nurseryRunner.Upgrades.First(u => u.Id == "plant-shop")),
                Is.EqualTo(Sim.Upgrades.UpgradePurchase.Bought));
            yield return null;
            Assert.That(bar.ShopButton.ClassListContains("hidden"), Is.False);

            Click(bar.ShopButton);
            yield return WaitForPan();
            Assert.That(hud.Navigator.Current, Is.EqualTo(Game.Rooms.NurseryView.PlantShop));

            hud.SellDrawer.Open();
            yield return null;
            Assert.That(bar.IsShown, Is.False, "An open drawer covers the bar.");
            hud.SellDrawer.Close();
            yield return null;

            Click(bar.GlasshouseButton);
            yield return WaitForPan();
            Assert.That(CameraFit.FocusPoint, Is.EqualTo(CameraFit.HomeFocus));
        }

        [UnityTest]
        public IEnumerator TappingABench_FromARoom_PansBackToTheGlasshouse()
        {
            hud.Navigator.GoTo(Game.Rooms.NurseryView.StockRoom);
            yield return WaitForPan();
            // Halfway back, so plenty of benches are in view to tap.
            CameraFit.SnapTo(Vector3.Lerp(CameraFit.HomeFocus, hud.Navigator.PointOf(Game.Rooms.NurseryView.StockRoom), 0.5f));
            var slot = greenhouse.SlotViews.First(v =>
            {
                var point = ScreenPointOf(v);
                return point.x > 0 && point.x < Screen.width && point.y > 0 && point.y < Screen.height && !interaction.IsOverBlockingUi(point);
            });

            Assert.That(interaction.TryTapAt(ScreenPointOf(slot)), Is.True);
            yield return null;
            Assert.That(hud.Navigator.Current, Is.EqualTo(Game.Rooms.NurseryView.Glasshouse));
            Assert.That(CameraFit.TargetFocus, Is.EqualTo(CameraFit.HomeFocus));
        }

        [UnityTest]
        public IEnumerator TraysMovedIntoTheRooms_StandOnTheirShelves_AndTheShopUncoversWhenBought()
        {
            nursery.Wallet.Earn(1_000_000);
            var stock = Room(Game.Rooms.RoomKind.StockRoom);
            var shop = Room(Game.Rooms.RoomKind.PlantShop);
            Assert.That(stock.ShownTrays, Is.Empty);

            var view = ReadyTrayView();
            Assert.That(nursery.TryMoveToStockRoom(view.Slot.Coord), Is.EqualTo(Sim.Rooms.RoomMove.Moved));
            yield return null;
            Assert.That(stock.ShownTrays.Count, Is.EqualTo(1));

            var closed = shop.transform.Find("Closed").gameObject;
            var open = shop.transform.Find("Open").gameObject;
            Assert.That(closed.activeSelf, Is.True, "Dust sheets until the shop is bought.");
            Assert.That(open.activeSelf, Is.False);
            Assert.That(nursery.Upgrades.TryBuy(nurseryRunner.Upgrades.First(u => u.Id == "plant-shop")),
                Is.EqualTo(Sim.Upgrades.UpgradePurchase.Bought));
            Assert.That(nursery.TryMoveStockToShop(nursery.StockRoom.Trays[0]), Is.EqualTo(Sim.Rooms.RoomMove.Moved));
            yield return null;

            Assert.That(closed.activeSelf, Is.False);
            Assert.That(open.activeSelf, Is.True);
            Assert.That(stock.ShownTrays, Is.Empty);
            Assert.That(shop.ShownTrays.Count, Is.EqualTo(1));
        }

        // ---- Fresh Start ----

        [UnityTest]
        public IEnumerator FreshStartButton_AsksFirst_NotNowChangesNothing_ConfirmStartsAgain()
        {
            var clock = Runner.Simulation.Clock;
            clock.Speed = SimSpeed.Normal;
            var occupied = greenhouse.Glasshouse.Slots.Count(s => !s.IsEmpty);
            hud.NurseryDrawer.Open();
            yield return null;

            Click(hud.Progress.FreshStartButton);
            yield return null;
            Assert.That(hud.FreshStart.IsOpen, Is.True);
            Assert.That(hud.NurseryDrawer.IsOpen, Is.False, "The card replaces the drawer.");
            Assert.That(hud.FreshStart.BodyText, Is.EqualTo(HudText.FreshStartAnyTime));
            Assert.That(clock.Speed, Is.EqualTo(SimSpeed.Paused));

            Click(hud.FreshStart.NotNowButton);
            yield return null;
            Assert.That(hud.FreshStart.IsOpen, Is.False);
            Assert.That(clock.Speed, Is.EqualTo(SimSpeed.Normal));
            Assert.That(nursery.FreshStarts, Is.Zero);
            Assert.That(greenhouse.Glasshouse.Slots.Count(s => !s.IsEmpty), Is.EqualTo(occupied));

            nursery.Wallet.Charge(nursery.Wallet.Balance + 50_000, Sim.Economy.MoneyReason.Other);
            hud.NurseryDrawer.Open();
            Click(hud.Progress.FreshStartButton);
            Assert.That(hud.FreshStart.BodyText, Is.EqualTo(HudText.FreshStartInDebt), "In debt, the card says the debt goes.");
            Click(hud.FreshStart.ConfirmButton);
            yield return null;
            Assert.That(nursery.FreshStarts, Is.EqualTo(1));
            Assert.That(nursery.Wallet.IsOverdrawn, Is.False, "The debt is written off.");
            Assert.That(hud.FreshStart.IsOpen, Is.False);
            Assert.That(clock.Speed, Is.EqualTo(SimSpeed.Normal));
            Assert.That(hud.ToastText, Is.EqualTo(HudText.FreshStartedDebtFree));
        }

        [UnityTest]
        public IEnumerator GoingBust_OffersAFreshStart_AtTheStartOfTheNextDay()
        {
            greenhouse.Glasshouse.ClearAll();
            nursery.Wallet.Charge(nursery.Wallet.Balance + 50_000, Sim.Economy.MoneyReason.Other);
            Assert.That(nursery.IsBust, Is.True);
            RunDays(1);
            yield return null;

            Assert.That(hud.FreshStart.IsOpen, Is.True);
            Assert.That(hud.FreshStart.BodyText, Is.EqualTo(HudText.FreshStartBust));
            Click(hud.FreshStart.ConfirmButton);
            yield return null;
            Assert.That(nursery.IsBust, Is.False);
            Assert.That(greenhouse.Glasshouse.Slots.Any(s => s.Mother != null), Is.True, "The starter kit is back on the benches.");
        }

        [UnityTest]
        public IEnumerator TappingTheOrderBoardOutside_OpensTheSellDrawer()
        {
            var board = Object.FindAnyObjectByType<OrderBoardProp>();
            Assert.That(board, Is.Not.Null, "The order board stands outside the glasshouse.");
            var screen = interaction.ViewCamera.WorldToScreenPoint(board.GetComponent<Collider>().bounds.center);
            Assert.That(screen.x, Is.InRange(0, Screen.width), "On screen at the start.");
            Assert.That(screen.y, Is.InRange(0, Screen.height));
            Assert.That(interaction.IsOverBlockingUi(screen), Is.False, "Not hidden behind the HUD.");

            Assert.That(interaction.TryTapAt(screen), Is.True);
            yield return null;
            Assert.That(hud.SellDrawer.IsOpen, Is.True);
            Assert.That(hud.SellDrawer.Title, Is.EqualTo("Supermarkets"));
        }

        // ---- Weekly bills ----

        [UnityTest]
        public IEnumerator Money_ShowsTheBalance_InTheUrgentColourWhileOverdrawn()
        {
            nursery.Wallet.Charge(nursery.Wallet.Money + 500, Sim.Economy.MoneyReason.Overheads);
            yield return null;

            Assert.That(Q<Label>("money").text, Is.EqualTo("-5.00"));
            Assert.That(Q<Label>("money").ClassListContains("stat__value--overdrawn"), Is.True);

            nursery.Wallet.Earn(1000, Sim.Economy.MoneyReason.Sales);
            yield return null;
            Assert.That(Q<Label>("money").text, Is.EqualTo("5.00"));
            Assert.That(Q<Label>("money").ClassListContains("stat__value--overdrawn"), Is.False);
        }

        [UnityTest]
        public IEnumerator TappingTheMoney_OpensTheLastWeeksAccounts_AndTappingAgainClosesThem()
        {
            Click(Q<Button>("money-button"));
            yield return null;
            Assert.That(hud.Accounts.IsOpen, Is.True);
            Assert.That(Q<Label>("accounts-note").text, Is.EqualTo(HudText.NoAccountsYet), "Nothing to show in the first week.");

            RunDays(7);
            Runner.Simulation.Clock.RunTicks(1);
            yield return null;

            var report = nursery.LastWeek;
            Assert.That(report, Is.Not.Null);
            Assert.That(Q<Label>("accounts-title").text, Is.EqualTo("Week 1 accounts"));
            var lines = hud.Accounts.Lines.Query<Label>(className: "ledger-card__label").ToList().Select(l => l.text).ToList();
            Assert.That(lines, Does.Contain(HudText.MoneyReason(Sim.Economy.MoneyReason.Overheads)));
            Assert.That(Q<Label>("accounts-net").text, Is.EqualTo(HudText.SignedPrice(report.Net)));
            Assert.That(hud.ToastText, Does.StartWith("Week 1:"));

            Click(Q<Button>("money-button"));
            yield return null;
            Click(Q<Button>("money-button"));
            yield return null;
            Assert.That(Q<Label>("toast").ClassListContains("toast--visible"), Is.False, "Opening the accounts clears the toast that points at them.");

            Click(Q<Button>("money-button"));
            yield return null;
            Assert.That(hud.Accounts.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator HeatingCard_StepsTheHeatTarget_AndTurnsTheHeatingOffBelowTheLowest()
        {
            var zone = nursery.Glasshouse.Zones[0];
            zone.HeatTarget = HeatingCardView.MinHeatTarget + 1;
            Click(Q<Button>("heating-button"));
            yield return null;
            Assert.That(hud.Heating.IsOpen, Is.True);
            Assert.That(hud.Heating.TargetText, Is.EqualTo(HudText.Temperature(HeatingCardView.MinHeatTarget + 1)));

            Click(hud.Heating.UpButton);
            Assert.That(zone.HeatTarget, Is.EqualTo(HeatingCardView.MinHeatTarget + 2));

            Click(hud.Heating.DownButton);
            Click(hud.Heating.DownButton);
            Click(hud.Heating.DownButton);
            Assert.That(zone.HeatTarget, Is.Null);
            Assert.That(hud.Heating.TargetText, Is.EqualTo("Off"));
            Assert.That(hud.Heating.DownButton.enabledSelf, Is.False);

            Click(hud.Heating.UpButton);
            Assert.That(zone.HeatTarget, Is.EqualTo(HeatingCardView.MinHeatTarget), "Turning it back on starts at the lowest target.");

            Click(Q<Button>("money-button"));
            yield return null;
            Assert.That(hud.Heating.IsOpen, Is.False, "Only one ledger card at a time.");
            Assert.That(hud.Accounts.IsOpen, Is.True);
        }

        [UnityTest]
        public IEnumerator LedgerCards_DropDownUnderTheStatusBar_OnScreen(
            [Values(1920, 1080, 2400, 1280)] int width)
        {
            var height = width == 1080 ? 1920 : width == 2400 ? 1080 : width == 1280 ? 800 : 1080;
            yield return SimulateScreen(width, height);
            RunDays(7);
            Runner.Simulation.Clock.RunTicks(1);

            var panelRect = hud.Root.panel.visualTree.worldBound;
            var status = Q<VisualElement>("nursery-status").worldBound;
            foreach (var name in new[] { "accounts-card", "heating-card" })
            {
                Click(Q<Button>(name == "accounts-card" ? "money-button" : "heating-button"));
                yield return null;
                yield return null;
                var card = Q<VisualElement>(name).worldBound;
                Assert.That(card.width, Is.GreaterThan(0), $"{name} has no size.");
                Assert.That(Contains(panelRect, card), Is.True, $"{name} {card} spills off the {panelRect} panel at {width}x{height}.");
                Assert.That(card.yMin, Is.GreaterThanOrEqualTo(status.yMax), $"{name} opens below the status bar.");
                Assert.That(card.xMax, Is.EqualTo(status.xMax).Within(1), $"{name} lines up with the status bar's right edge.");
            }
        }

        private static bool Contains(Rect outer, Rect inner) =>
            inner.xMin >= outer.xMin - 0.5f && inner.yMin >= outer.yMin - 0.5f &&
            inner.xMax <= outer.xMax + 0.5f && inner.yMax <= outer.yMax + 0.5f;
    }
}
#endif
