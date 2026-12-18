using System.Collections.Generic;
using Plantita.Game.Economy;
using Plantita.Game.Greenhouse;
using Plantita.Game.Hud.PlantStatus;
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
    /// Connects the sim to the HUD document. Status bar text reaches the UI through HudModel data binding; lists
    /// (contracts, wish list, stock) are built from UXML templates because their items come and go; the plant status
    /// popup opens beside whichever tray or mature plant was tapped.
    /// The sim never sees any of this: the HUD listens to sim events and reads sim state.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudController : MonoBehaviour
    {
        private const string SpeedSelectedClass = "speed-button--selected";
        private const string ToastVisibleClass = "toast--visible";

        [SerializeField] private SimRunner runner;
        [SerializeField] private NurseryRunner nurseryRunner;
        [SerializeField] private SlotInteraction interaction;
        [SerializeField] private StockPicker stockPicker;
        [SerializeField] private UiPalette palette;

        [Header("Templates")]
        [SerializeField] private VisualTreeAsset contractCardTemplate;
        [SerializeField] private VisualTreeAsset stockButtonTemplate;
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
        private GlyphIcon seasonIcon;
        private WeekBar weekBar;
        private Label toast;
        private Button pauseButton;
        private Button normalButton;
        private Button fastButton;
        private StockTrayView stockTray;
        private SlotActionsView slotActions;
        private SlotBubblesView bubbles;
        private WishListView wishList;
        private PlantStatusView plantStatus;
        private ActionDragController actionDrag;
        private IVisualElementScheduledItem toastHide;

        private int shownDay = -1;
        private Season shownSeason = (Season)(-1);
        private SimSpeed speedBeforePause = SimSpeed.Normal;
        private Rect appliedSafeArea;
        private Vector2 appliedPanelSize;

        public HudModel Model => model;
        public VisualElement Root => root;
        public StockTrayView StockTray => stockTray;
        public SlotActionsView SlotActions => slotActions;
        public SlotBubblesView Bubbles => bubbles;
        public WishListView WishList => wishList;
        public UiPalette Palette => palette;
        public PlantStatusView PlantStatus => plantStatus;
        public ActionDragController ActionDrag => actionDrag;
        public WeekBar WeekBar => weekBar;
        public Season ShownSeason => shownSeason;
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
            seasonIcon = root.Q<GlyphIcon>("season-icon");
            weekBar = new WeekBar(root.Q("week-bar"));
            toast = root.Q<Label>("toast");

            pauseButton = root.Q<Button>("speed-pause");
            normalButton = root.Q<Button>("speed-normal");
            fastButton = root.Q<Button>("speed-fast");
            pauseButton.clicked += TogglePause;
            normalButton.clicked += () => SetSpeed(SimSpeed.Normal);
            fastButton.clicked += () => SetSpeed(SimSpeed.Fast);

            stockTray = new StockTrayView(root.Q("stock-panel"), stockButtonTemplate, nurseryRunner.Catalogue,
                species => stockPicker.Select(species, stockPicker.Kind),
                kind => stockPicker.Select(stockPicker.Selected, kind));

            slotActions = new SlotActionsView(root.Q("slot-actions"), nursery, OnSlotActionTaken);
            bubbles = new SlotBubblesView(root.Q("bubble-layer"), interaction.ViewCamera, interaction.Greenhouse.SlotViews);
            wishList = new WishListView(root.Q("contract-board"), wishLineTemplate, nursery.Buyer);
            plantStatus = new PlantStatusView(root.Q("plant-status"), interaction.ViewCamera, palette);
            actionDrag = new ActionDragController(plantStatus, slotActions, interaction, palette,
                root.Q<GlyphIcon>("drag-ghost"), OnSlotActionTaken);
            if (stockPicker.Selected == null && nurseryRunner.Catalogue.Length > 0)
                stockPicker.Select(nurseryRunner.Catalogue[0], StockKind.Plug);

            foreach (var contract in nursery.Contracts.Active)
                AddContractCard(contract);
            foreach (var offer in nursery.Contracts.Offers)
                AddContractCard(offer);

            Subscribe();
            RefreshMoney(nursery.Wallet.Money);
            stockTray.Refresh(stockPicker.Choice, nursery.Wallet.Money);
            RefreshContractEmptyState();
        }

        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            nursery.Wallet.MoneyChanged += RefreshMoney;
            nursery.Contracts.OfferPosted += AddContractCard;
            nursery.Contracts.OfferWithdrawn += RemoveContractCard;
            nursery.Contracts.Finished += OnContractFinished;
            nursery.ShortDeliveryFined += OnShortDeliveryFined;
            nursery.TraySold += OnTraySold;
            nursery.Buyer.WishListChanged += wishList.Rebuild;
            stockPicker.SelectionChanged += OnStockSelected;
            interaction.Tended += OnTended;
            interaction.SlotTapped += OnSlotTapped;
        }

        private void Unsubscribe()
        {
            if (nursery != null)
            {
                nursery.Wallet.MoneyChanged -= RefreshMoney;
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
            {
                interaction.Tended -= OnTended;
                interaction.SlotTapped -= OnSlotTapped;
            }
        }

        private void Update()
        {
            if (nursery == null)
                return;

            RefreshDay();
            RefreshSpeedButtons();
            foreach (var card in contractCards.Values)
                card.Refresh();
            slotActions.Show(plantStatus.Slot != null ? plantStatus.Slot.Slot : null);
            plantStatus.Refresh();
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
            model.MoneyText = HudText.MoneyAmount(money);
            stockTray.Refresh(stockPicker.Choice, money);
        }

        private void RefreshDay()
        {
            var day = nursery.Day;
            if (shownDay != day.Day)
            {
                shownDay = day.Day;
                model.WeekText = HudText.Week(nursery.Calendar);
                model.OutsideTemperatureText = HudText.Temperature(nursery.Weather.OutsideTemperature);
                ShowSeason(nursery.Calendar.Season);
            }
            weekBar.Show((int)nursery.Calendar.Weekday, day.DayProgress);
        }

        private void ShowSeason(Season season)
        {
            if (season == shownSeason)
                return;

            seasonIcon.RemoveFromClassList(SeasonClass(shownSeason));
            shownSeason = season;
            seasonIcon.AddToClassList(SeasonClass(season));
            seasonIcon.Glyph = SeasonGlyph(season);
            seasonIcon.tooltip = season.ToString();
        }

        private static string SeasonClass(Season season) => $"season--{season.ToString().ToLowerInvariant()}";

        public static Glyph SeasonGlyph(Season season) => season switch
        {
            Season.Spring => Glyph.Blossom,
            Season.Summer => Glyph.Sun,
            Season.Autumn => Glyph.FallingLeaf,
            _ => Glyph.Snowflake,
        };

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

        private void OnTended(BenchSlotView slotView, SlotActionResult result) => ShowFailure(result);

        private void OnSlotTapped(BenchSlotView slotView)
        {
            if (slotView != null)
                plantStatus.Open(slotView);
            else
                plantStatus.Close();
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
    }
}
