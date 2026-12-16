using System.Collections.Generic;
using Plantita.Game.Economy;
using Plantita.Game.Greenhouse;
using Plantita.Game.Plants;
using Plantita.Game.Timing;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Orders;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// Connects the sim to the HUD document. Stats and the plant inspector reach the UI through HudModel data binding;
    /// lists (orders, seeds, shop) are built from UXML templates because their items come and go.
    /// The sim never sees any of this: the HUD listens to sim events and reads sim state.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudController : MonoBehaviour
    {
        private const string SpeedSelectedClass = "speed-button--selected";
        private const string ToastVisibleClass = "toast--visible";
        private const string InspectorEmptyClass = "inspector--empty";

        [SerializeField] private SimRunner runner;
        [SerializeField] private NurseryRunner nurseryRunner;
        [SerializeField] private PlotInteraction interaction;
        [SerializeField] private SeedPicker seedPicker;

        [Header("Templates")]
        [SerializeField] private VisualTreeAsset orderCardTemplate;
        [SerializeField] private VisualTreeAsset seedButtonTemplate;
        [SerializeField] private VisualTreeAsset shopItemTemplate;

        [Tooltip("Real seconds a message stays up.")]
        [SerializeField, Min(0.5f)] private float toastSeconds = 2.5f;

        private readonly HudModel model = new HudModel();
        private readonly Dictionary<Order, OrderCardView> orderCards = new Dictionary<Order, OrderCardView>();

        private Nursery nursery;
        private VisualElement root;
        private VisualElement safeArea;
        private VisualElement orderList;
        private VisualElement orderEmpty;
        private VisualElement inspector;
        private VisualElement inspectorIcon;
        private VisualElement inspectorStars;
        private Label toast;
        private Button pauseButton;
        private Button normalButton;
        private Button fastButton;
        private SeedTrayView seedTray;
        private ShopView shop;
        private IVisualElementScheduledItem toastHide;

        private PlotView lastTendedPlot;
        private Plant shownPlant;
        private GrowthStage shownStage;
        private int shownStars = -1;
        private Plot shownEmptyPlot;
        private SpeciesDefinition shownEmptySeed;
        private SpeciesDefinition shownIconSpecies;
        private int shownDay = -1;
        private SimSpeed speedBeforePause = SimSpeed.Normal;
        private Rect appliedSafeArea;
        private Vector2 appliedPanelSize;

        public HudModel Model => model;
        public VisualElement Root => root;
        public SeedTrayView SeedTray => seedTray;
        public ShopView Shop => shop;
        public string ToastText => toast?.text;

        // Start rather than OnEnable: UIDocument builds its tree in its own OnEnable, and the Nursery is created in Awake.
        private void Start()
        {
            nursery = nurseryRunner.Nursery;
            // The HUD's own root rather than the document's: the .portrait/.landscape classes must land where the USS selectors expect them.
            root = GetComponent<UIDocument>().rootVisualElement.Q("hud-root");
            root.dataSource = model;

            safeArea = root.Q("safe-area");
            orderList = root.Q("order-list");
            orderEmpty = root.Q("order-empty");
            inspector = root.Q("inspector");
            inspectorIcon = inspector.Q("inspector-icon");
            inspectorStars = inspector.Q("inspector-stars");
            toast = root.Q<Label>("toast");

            pauseButton = root.Q<Button>("speed-pause");
            normalButton = root.Q<Button>("speed-normal");
            fastButton = root.Q<Button>("speed-fast");
            pauseButton.clicked += TogglePause;
            normalButton.clicked += () => SetSpeed(SimSpeed.Normal);
            fastButton.clicked += () => SetSpeed(SimSpeed.Fast);

            shop = new ShopView(root.Q("shop"), shopItemTemplate, nurseryRunner.Catalogue, nursery.Shop, OnUnlockAttempted);
            root.Q<Button>("shop-button").clicked += shop.Open;

            seedTray = new SeedTrayView(root.Q("seed-tray"), seedButtonTemplate, nurseryRunner.Catalogue,
                seedPicker.Select, OnLockedSeedChosen, species => nursery.Shop.IsUnlocked(species));

            if (seedPicker.Selected == null || !nursery.Shop.IsUnlocked(seedPicker.Selected))
                seedPicker.Select(FirstUnlockedSeed());

            foreach (var order in nursery.Orders.OpenOrders)
                AddOrderCard(order);

            Subscribe();
            RefreshMoney(nursery.Wallet.Money);
            RefreshReputation(nursery.Reputation.Value);
            RefreshOrderEmptyState();
        }

        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            nursery.Wallet.MoneyChanged += RefreshMoney;
            nursery.Reputation.Changed += RefreshReputation;
            nursery.Orders.OrderPosted += OnOrderPosted;
            nursery.Orders.OrderFilled += OnOrderFilled;
            nursery.Orders.OrderExpired += OnOrderExpired;
            nursery.HarvestSold += OnHarvestSold;
            nursery.Shop.SpeciesUnlocked += OnSpeciesUnlocked;
            seedPicker.SelectionChanged += OnSeedSelected;
            interaction.Tended += OnTended;
        }

        private void Unsubscribe()
        {
            if (nursery != null)
            {
                nursery.Wallet.MoneyChanged -= RefreshMoney;
                nursery.Reputation.Changed -= RefreshReputation;
                nursery.Orders.OrderPosted -= OnOrderPosted;
                nursery.Orders.OrderFilled -= OnOrderFilled;
                nursery.Orders.OrderExpired -= OnOrderExpired;
                nursery.HarvestSold -= OnHarvestSold;
                nursery.Shop.SpeciesUnlocked -= OnSpeciesUnlocked;
            }
            if (seedPicker != null)
                seedPicker.SelectionChanged -= OnSeedSelected;
            if (interaction != null)
                interaction.Tended -= OnTended;
        }

        private void Update()
        {
            if (nursery == null)
                return;

            RefreshDay();
            RefreshSpeedButtons();
            foreach (var card in orderCards.Values)
                card.Refresh();
            RefreshInspector();

            // Polled rather than driven by GeometryChangedEvent: a rotation, a resized window, a new PanelSettings target
            // and a safe area change (rotating between two landscape orientations) all land here, and it is two compares a frame.
            if (root.panel != null && (root.panel.visualTree.layout.size != appliedPanelSize || Screen.safeArea != appliedSafeArea))
                ApplyLayout();
        }

        private void ApplyLayout()
        {
            if (root.panel == null)
                return;

            var panelSize = root.panel.visualTree.layout.size;
            if (float.IsNaN(panelSize.x) || panelSize.x <= 0)
                return;

            ResponsiveLayout.ApplyOrientation(root, panelSize);
            appliedPanelSize = panelSize;
            appliedSafeArea = Screen.safeArea;
            var padding = ResponsiveLayout.SafeAreaPadding(appliedSafeArea, new Vector2(Screen.width, Screen.height), panelSize);
            ResponsiveLayout.ApplyPadding(safeArea, padding);
        }

        // ---- Top bar ----

        private void RefreshMoney(int money)
        {
            model.MoneyText = money.ToString();
            seedTray.Refresh(seedPicker.Selected, nursery.Shop, money);
            shop.Refresh(nursery.Shop, money);
        }

        private void RefreshReputation(int reputation) => model.ReputationText = reputation.ToString();

        private void RefreshDay()
        {
            var day = nursery.Day;
            if (shownDay != day.Day)
            {
                shownDay = day.Day;
                model.DayText = $"Day {day.Day}";
            }
            model.DayProgress = (float)(day.DayProgress * 100);
        }

        private void RefreshSpeedButtons()
        {
            var speed = runner.Simulation.Clock.Speed;
            pauseButton.EnableInClassList(SpeedSelectedClass, speed == SimSpeed.Paused);
            normalButton.EnableInClassList(SpeedSelectedClass, speed == SimSpeed.Normal);
            fastButton.EnableInClassList(SpeedSelectedClass, speed == SimSpeed.Fast);
        }

        private void TogglePause()
        {
            var clock = runner.Simulation.Clock;
            if (clock.Speed == SimSpeed.Paused)
            {
                clock.Speed = speedBeforePause;
                return;
            }

            speedBeforePause = clock.Speed;
            clock.Speed = SimSpeed.Paused;
        }

        private void SetSpeed(SimSpeed speed) => runner.Simulation.Clock.Speed = speed;

        // ---- Orders ----

        private void OnOrderPosted(Order order)
        {
            AddOrderCard(order);
            RefreshOrderEmptyState();
        }

        private void OnOrderFilled(Order order)
        {
            RemoveOrderCard(order);
            ShowToast($"Order filled: {order.Species.DisplayName} ×{order.Quantity}, +{order.Reward}");
        }

        private void OnOrderExpired(Order order)
        {
            RemoveOrderCard(order);
            ShowToast($"Missed an order for {order.Species.DisplayName}");
        }

        private void AddOrderCard(Order order)
        {
            var element = orderCardTemplate.Instantiate().Q("order-card");
            orderCards.Add(order, new OrderCardView(element, order));
            orderList.Add(element);
        }

        private void RemoveOrderCard(Order order)
        {
            if (orderCards.Remove(order, out var card))
                card.Element.RemoveFromHierarchy();
            RefreshOrderEmptyState();
        }

        private void RefreshOrderEmptyState() =>
            orderEmpty.style.display = orderCards.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;

        // ---- Seeds and shop ----

        private void OnSeedSelected(SpeciesDefinition species) =>
            seedTray.Refresh(species, nursery.Shop, nursery.Wallet.Money);

        private void OnLockedSeedChosen() => shop.Open();

        private void OnUnlockAttempted(UnlockResult result, SpeciesDefinition species)
        {
            if (result == UnlockResult.NotEnoughMoney)
                ShowToast($"Not enough money to unlock {species.DisplayName}");
        }

        private void OnSpeciesUnlocked(ISpeciesDefinition species)
        {
            seedPicker.Select(species as SpeciesDefinition);
            seedTray.Refresh(seedPicker.Selected, nursery.Shop, nursery.Wallet.Money);
            shop.Refresh(nursery.Shop, nursery.Wallet.Money);
            ShowToast($"{species.DisplayName} unlocked");
        }

        private SpeciesDefinition FirstUnlockedSeed()
        {
            foreach (var species in nurseryRunner.Catalogue)
                if (nursery.Shop.IsUnlocked(species))
                    return species;
            return null;
        }

        // ---- Tending feedback ----

        private void OnTended(PlotView plotView, PlotActionResult result)
        {
            lastTendedPlot = plotView;
            switch (result)
            {
                case PlotActionResult.NotEnoughMoney:
                    ShowToast($"Not enough money for {seedPicker.Selected.DisplayName} seeds");
                    break;
                case PlotActionResult.SpeciesLocked:
                    ShowToast($"Unlock {seedPicker.Selected.DisplayName} in the shop first");
                    break;
                case PlotActionResult.NoSeedSelected:
                    ShowToast("Pick a seed first");
                    break;
            }
        }

        private void OnHarvestSold(HarvestSale sale)
        {
            // A delivery that completes the order gets its own message from OnOrderFilled.
            if (sale.Order == null)
                ShowToast($"Sold {sale.Harvest.Species.DisplayName} ({HudText.StarWord(sale.Harvest.QualityStars)}) for {sale.MoneyEarned}");
            else if (!sale.Order.IsComplete)
                ShowToast($"Delivered {sale.Harvest.Species.DisplayName}: {sale.Order.Delivered}/{sale.Order.Quantity}");
        }

        private void ShowToast(string message)
        {
            toast.text = message;
            toast.AddToClassList(ToastVisibleClass);
            toastHide?.Pause();
            toastHide = toast.schedule.Execute(() => toast.RemoveFromClassList(ToastVisibleClass))
                .StartingIn((long)(toastSeconds * 1000));
        }

        // ---- Plant inspector ----

        private void RefreshInspector()
        {
            // Hover on desktop; on touch there is no hover between taps, so fall back to the bed tapped last.
            var plotView = interaction.HoveredPlot != null ? interaction.HoveredPlot : lastTendedPlot;
            var plot = plotView != null ? plotView.Plot : null;
            var plant = plot?.Plant;

            inspector.EnableInClassList(InspectorEmptyClass, plant == null);
            if (plant == null)
            {
                var seed = seedPicker.Selected;
                // Rebuilt only when what it describes changes, so an idle HUD doesn't allocate strings every frame.
                if (shownPlant == null && plot == shownEmptyPlot && seed == shownEmptySeed && model.InspectorTitle.Length > 0)
                    return;

                shownPlant = null;
                shownEmptyPlot = plot;
                shownEmptySeed = seed;
                model.InspectorTitle = plot == null ? "Tap a bed" : "Empty bed";
                model.InspectorDetail = seed != null ? $"Tap to plant {seed.DisplayName} for {seed.SeedCost}" : "Pick a seed below";
                model.Light = plot != null ? (float)(plot.LightLevel * 100) : 0;
                SetInspectorIcon(seed);
                return;
            }

            if (plant != shownPlant || plant.Stage != shownStage)
            {
                shownPlant = plant;
                shownStage = plant.Stage;
                model.InspectorTitle = plant.Species.DisplayName;
                model.InspectorDetail = HudText.Stage(plant.Stage);
                SetInspectorIcon(plant.Species as SpeciesDefinition);
            }

            var overallGrowth = ((int)plant.Stage + plant.StageProgress) / (float)GrowthStages.Final;
            model.Growth = Mathf.Clamp01((float)overallGrowth) * 100;
            model.Water = (float)(plant.WaterLevel * 100);
            model.Light = (float)(plant.LightLevel * 100);
            model.Happiness = (float)(plant.Satisfaction * 100);

            if (shownStars != plant.QualityStars)
            {
                shownStars = plant.QualityStars;
                StarRow.Show(inspectorStars, shownStars);
            }
        }

        private void SetInspectorIcon(SpeciesDefinition species)
        {
            if (species == shownIconSpecies)
                return;

            shownIconSpecies = species;
            inspectorIcon.style.backgroundImage = species != null && species.Icon != null
                ? new StyleBackground(species.Icon)
                : new StyleBackground(StyleKeyword.None);
        }
    }
}
