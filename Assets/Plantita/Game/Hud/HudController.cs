using System.Collections.Generic;
using Plantita.Game.Economy;
using Plantita.Game.Greenhouse;
using Plantita.Game.Plants;
using Plantita.Game.Timing;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Sales;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// Connects the sim to the HUD document. Stats and the slot inspector reach the UI through HudModel data binding;
    /// lists (contracts, wish list, stock, supplier) are built from UXML templates because their items come and go.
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
        [SerializeField] private SlotInteraction interaction;
        [SerializeField] private StockPicker stockPicker;

        [Header("Templates")]
        [SerializeField] private VisualTreeAsset contractCardTemplate;
        [SerializeField] private VisualTreeAsset stockButtonTemplate;
        [SerializeField] private VisualTreeAsset shopItemTemplate;
        [SerializeField] private VisualTreeAsset wishLineTemplate;

        [Tooltip("Real seconds a message stays up.")]
        [SerializeField, Min(0.5f)] private float toastSeconds = 2.5f;

        private readonly HudModel model = new HudModel();
        private readonly Dictionary<Contract, ContractCardView> contractCards = new Dictionary<Contract, ContractCardView>();

        private Nursery nursery;
        private VisualElement root;
        private VisualElement safeArea;
        private VisualElement contractList;
        private VisualElement contractEmpty;
        private VisualElement inspector;
        private VisualElement inspectorIcon;
        private VisualElement inspectorStars;
        private Label toast;
        private Button pauseButton;
        private Button normalButton;
        private Button fastButton;
        private StockTrayView stockTray;
        private ShopView shop;
        private SlotActionsView slotActions;
        private SlotBubblesView bubbles;
        private WishListView wishList;
        private IVisualElementScheduledItem toastHide;

        private BenchSlotView lastTendedSlot;
        private object shownContents;
        private string shownStatus;
        private int shownCount = -1;
        private int shownStars = -1;
        private BenchSlot shownEmptySlot;
        private StockChoice shownEmptyChoice;
        private SpeciesDefinition shownIconSpecies;
        private int shownDay = -1;
        private SimSpeed speedBeforePause = SimSpeed.Normal;
        private Rect appliedSafeArea;
        private Vector2 appliedPanelSize;

        public HudModel Model => model;
        public VisualElement Root => root;
        public StockTrayView StockTray => stockTray;
        public ShopView Shop => shop;
        public SlotActionsView SlotActions => slotActions;
        public SlotBubblesView Bubbles => bubbles;
        public WishListView WishList => wishList;

        /// <summary>The slot the inspector and its action buttons are about: the hovered one, else the one tapped last.</summary>
        public BenchSlotView InspectedSlot => interaction.HoveredSlot != null ? interaction.HoveredSlot : lastTendedSlot;
        public string ToastText => toast?.text;

        // Start rather than OnEnable: UIDocument builds its tree in its own OnEnable, and the Nursery is created in Awake.
        private void Start()
        {
            nursery = nurseryRunner.Nursery;
            // The HUD's own root rather than the document's: the .portrait/.landscape classes must land where the USS selectors expect them.
            root = GetComponent<UIDocument>().rootVisualElement.Q("hud-root");
            root.dataSource = model;

            safeArea = root.Q("safe-area");
            contractList = root.Q("contract-list");
            contractEmpty = root.Q("contract-empty");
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

            shop = new ShopView(root.Q("shop"), shopItemTemplate, nurseryRunner.Catalogue, stockPicker.Select);
            root.Q<Button>("shop-button").clicked += shop.Open;

            stockTray = new StockTrayView(root.Q("stock-panel"), stockButtonTemplate, nurseryRunner.Catalogue,
                species => stockPicker.Select(species, stockPicker.Kind),
                kind => stockPicker.Select(stockPicker.Selected, kind));

            slotActions = new SlotActionsView(root.Q("slot-actions"), nursery, OnSlotActionTaken);
            bubbles = new SlotBubblesView(root.Q("bubble-layer"), interaction.ViewCamera, interaction.Greenhouse.SlotViews);
            wishList = new WishListView(root.Q("contract-board"), wishLineTemplate, nursery.Buyer);

            if (stockPicker.Selected == null && nurseryRunner.Catalogue.Length > 0)
                stockPicker.Select(nurseryRunner.Catalogue[0], StockKind.Plug);

            foreach (var contract in nursery.Contracts.Active)
                AddContractCard(contract);
            foreach (var offer in nursery.Contracts.Offers)
                AddContractCard(offer);

            Subscribe();
            RefreshMoney(nursery.Wallet.Money);
            stockTray.Refresh(stockPicker.Choice, nursery.Wallet.Money);
            RefreshReputation(nursery.Reputation.Value);
            RefreshContractEmptyState();
        }

        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            nursery.Wallet.MoneyChanged += RefreshMoney;
            nursery.Reputation.Changed += RefreshReputation;
            nursery.Contracts.OfferPosted += AddContractCard;
            nursery.Contracts.OfferWithdrawn += RemoveContractCard;
            nursery.Contracts.Finished += OnContractFinished;
            nursery.ShortDeliveryFined += OnShortDeliveryFined;
            nursery.TraySold += OnTraySold;
            nursery.Buyer.WishListChanged += wishList.Rebuild;
            stockPicker.SelectionChanged += OnStockSelected;
            interaction.Tended += OnTended;
        }

        private void Unsubscribe()
        {
            if (nursery != null)
            {
                nursery.Wallet.MoneyChanged -= RefreshMoney;
                nursery.Reputation.Changed -= RefreshReputation;
                nursery.Contracts.OfferPosted -= AddContractCard;
                nursery.Contracts.OfferWithdrawn -= RemoveContractCard;
                nursery.Contracts.Finished -= OnContractFinished;
                nursery.ShortDeliveryFined -= OnShortDeliveryFined;
                nursery.TraySold -= OnTraySold;
                nursery.Buyer.WishListChanged -= wishList.Rebuild;
            }
            if (stockPicker != null)
                stockPicker.SelectionChanged -= OnStockSelected;
            if (interaction != null)
                interaction.Tended -= OnTended;
        }

        private void Update()
        {
            if (nursery == null)
                return;

            RefreshDay();
            RefreshSpeedButtons();
            foreach (var card in contractCards.Values)
                card.Refresh();
            RefreshInspector();
            bubbles.Refresh();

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
            model.MoneyText = HudText.Money(money);
            stockTray.Refresh(stockPicker.Choice, money);
            shop.Refresh(money);
        }

        private void RefreshReputation(int reputation) => model.ReputationText = reputation.ToString();

        private void RefreshDay()
        {
            var day = nursery.Day;
            if (shownDay != day.Day)
            {
                shownDay = day.Day;
                model.DayText = HudText.Calendar(nursery.Calendar);
                model.OutsideTemperatureText = HudText.Temperature(nursery.Weather.OutsideTemperature);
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

        // ---- Contracts ----

        private void AddContractCard(Contract contract)
        {
            if (contractCards.ContainsKey(contract))
                return;

            var element = contractCardTemplate.Instantiate().Q("contract-card");
            contractCards.Add(contract, new ContractCardView(element, contract, OnOfferTapped));
            contractList.Add(element);
            RefreshContractEmptyState();
        }

        private void RemoveContractCard(Contract contract)
        {
            if (contractCards.Remove(contract, out var card))
                card.Element.RemoveFromHierarchy();
            RefreshContractEmptyState();
        }

        private void OnOfferTapped(Contract offer)
        {
            if (nursery.Contracts.TryAccept(offer))
                ShowToast($"Contract accepted: {offer.Species.DisplayName} ×{offer.PlantsPerDelivery} every {HudText.Days(offer.DeliveryIntervalDays)}");
            else
                ShowToast("Too many contracts running already");
        }

        private void OnContractFinished(Contract contract)
        {
            RemoveContractCard(contract);
            ShowToast($"Contract complete: {contract.Species.DisplayName}");
        }

        private void OnShortDeliveryFined(DeliveryDue due, int fine) =>
            ShowToast($"Short delivery of {due.Contract.Species.DisplayName}: {due.Shortfall} missing, fined {HudText.Money(fine)}");

        private void RefreshContractEmptyState() =>
            contractEmpty.style.display = contractCards.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;

        // ---- Stock ----

        private void OnStockSelected(StockChoice choice) => stockTray.Refresh(choice, nursery.Wallet.Money);

        // ---- Tending feedback ----

        private void OnTended(BenchSlotView slotView, SlotActionResult result)
        {
            lastTendedSlot = slotView;
            ShowFailure(result);
        }

        private void OnSlotActionTaken(SlotActionResult result) => ShowFailure(result);

        private void ShowFailure(SlotActionResult result)
        {
            var message = HudText.Failure(result, stockPicker.Choice);
            if (message != null)
                ShowToast(message);
        }

        private void OnTraySold(TraySale sale)
        {
            // A sale to the buyer changes how many each line still wants.
            if (sale.Channel == SalesChannel.IndependentBuyer)
                wishList.Rebuild();

            var to = sale.Channel == SalesChannel.Supermarket ? "the supermarket" : "the garden shop";
            ShowToast($"Sold {sale.Count} {sale.Species.DisplayName} ({HudText.StarWord(sale.Stars)}) to {to} for {HudText.Money(sale.MoneyEarned)}");
        }

        private void ShowToast(string message)
        {
            toast.text = message;
            toast.AddToClassList(ToastVisibleClass);
            toastHide?.Pause();
            toastHide = toast.schedule.Execute(() => toast.RemoveFromClassList(ToastVisibleClass))
                .StartingIn((long)(toastSeconds * 1000));
        }

        // ---- Slot inspector ----

        private void RefreshInspector()
        {
            // Hover on desktop; on touch there is no hover between taps, so fall back to the slot tapped last.
            var slotView = InspectedSlot;
            var slot = slotView != null ? slotView.Slot : null;
            slotActions.Show(slot);

            inspector.EnableInClassList(InspectorEmptyClass, slot == null || slot.IsEmpty);
            if (slot == null || slot.IsEmpty)
            {
                ShowEmptySlot(slot);
                return;
            }

            if (slot.Tray != null)
                ShowTray(slot.Tray);
            else
                ShowMother(slot.Mother);

            var needs = slot.Needs;
            model.Water = (float)(needs.WaterLevel * 100);
            model.Light = (float)(needs.Conditions.Light * 100);
            model.Happiness = (float)(needs.Satisfaction * 100);
        }

        private void ShowEmptySlot(BenchSlot slot)
        {
            var choice = stockPicker.Choice;
            // Rebuilt only when what it describes changes, so an idle HUD doesn't allocate strings every frame.
            if (shownContents == null && slot == shownEmptySlot && choice.Species == shownEmptyChoice.Species &&
                choice.Kind == shownEmptyChoice.Kind && model.InspectorTitle.Length > 0)
                return;

            shownContents = null;
            shownEmptySlot = slot;
            shownEmptyChoice = choice;
            model.InspectorTitle = slot == null ? "Tap a slot" : "Empty slot";
            model.InspectorDetail = choice.IsNone ? "Pick a plant below" : $"Tap to start {choice.Species.DisplayName} from {HudText.StockKind(choice.Kind)}";
            model.Light = slot != null ? (float)(slot.LightFactor * nursery.Weather.Daylight * 100) : 0;
            SetInspectorIcon(choice.Species as SpeciesDefinition);
        }

        private void ShowTray(Tray tray)
        {
            var status = HudText.TrayStatus(tray);
            if (tray != shownContents || tray.Count != shownCount || status != shownStatus)
            {
                shownContents = tray;
                shownCount = tray.Count;
                shownStatus = status;
                model.InspectorTitle = $"{tray.Species.DisplayName} ×{tray.Count}";
                model.InspectorDetail = status;
                SetInspectorIcon(tray.Species as SpeciesDefinition);
            }

            // Overall progress through the three growing stages.
            var overall = ((int)Mathf.Min((int)tray.Stage, (int)GrowthStage.Finished) + (float)tray.StageProgress) / 3f;
            model.Growth = Mathf.Clamp01(overall) * 100;
            ShowStars(tray.QualityStars);
        }

        private void ShowMother(MotherPlant mother)
        {
            var status = mother.HasCuttingsReady ? $"{mother.CuttingsReady} cuttings ready" : "Growing cuttings";
            if (mother != shownContents || status != shownStatus)
            {
                shownContents = mother;
                shownStatus = status;
                model.InspectorTitle = $"{mother.Species.DisplayName} mother plant";
                model.InspectorDetail = status;
                SetInspectorIcon(mother.Species as SpeciesDefinition);
            }

            model.Growth = (float)(mother.CuttingsProgress * 100);
            ShowStars(0);
        }

        private void ShowStars(int stars)
        {
            if (shownStars == stars)
                return;

            shownStars = stars;
            StarRow.Show(inspectorStars, stars);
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
