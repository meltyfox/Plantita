using System.Collections.Generic;
using Plantita.Game.Economy;
using Plantita.Game.Greenhouse;
using Plantita.Game.Hud.Drag;
using Plantita.Game.Hud.Drawers;
using Plantita.Game.Hud.Events;
using Plantita.Game.Hud.Ledger;
using Plantita.Game.Hud.Market;
using Plantita.Game.Hud.Progression;
using Plantita.Game.Hud.Orders;
using Plantita.Game.Hud.PlantStatus;
using Plantita.Game.Hud.Rooms;
using Plantita.Game.Plants;
using Plantita.Game.Rooms;
using Plantita.Game.Sales;
using Plantita.Game.Timing;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Events;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Sales;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// Connects the sim to the HUD document. Status bar text reaches the UI through HudModel data binding; the plant status
    /// popup opens beside whichever tray or mature plant was tapped; the Buy and Sell drawers open from their buttons at
    /// the bottom left, and the Sell drawer also from the order board outside the glasshouse.
    /// Everything done to a slot is a drag from the HUD onto it, through one TrayDrag.
    /// Tapping the money in the ledger strip opens the weekly accounts, and tapping the temperature opens the heating.
    /// Events sit in the alert stack on the right; tapping one opens its popup, which pauses the game like a promotion.
    /// Going bust offers a Fresh Start, which can also be taken any time from the Nursery drawer.
    /// The room buttons along the bottom pan the camera between the glasshouse and the rooms beside it. Tapping a room
    /// pans to it, and tapping it again once it's centred opens its page in the Sell drawer; tapping a bench pans home.
    /// The sim never sees any of this: the HUD listens to sim events and reads sim state.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudController : MonoBehaviour
    {
        private const string SpeedSelectedClass = "speed-button--selected";
        private const string ToastVisibleClass = "toast--visible";
        private const string OverdrawnClass = "stat__value--overdrawn";

        [SerializeField] private SimRunner runner;
        [SerializeField] private NurseryRunner nurseryRunner;
        [SerializeField] private SlotInteraction interaction;
        [SerializeField] private UiPalette palette;

        [Header("Templates")]
        [Tooltip("The board on the grass: tapping it opens the Sell drawer, and the ready bubble floats over it.")]
        [SerializeField] private OrderBoardProp orderBoardProp;

        [Tooltip("Real seconds a message stays up.")]
        [SerializeField, Min(0.5f)] private float toastSeconds = 2.5f;

        private readonly HudModel model = new HudModel();

        private Nursery nursery;
        private VisualElement root;
        private VisualElement safeArea;
        private GlyphIcon seasonIcon;
        private WeekBar weekBar;
        private Label toast;
        private Label moneyLabel;
        private VisualElement priceRiseMark;
        private AccountsCardView accounts;
        private HeatingCardView heating;
        private Button pauseButton;
        private Button normalButton;
        private Button fastButton;
        private SlotActionsView slotActions;
        private SlotBubblesView bubbles;
        private OrderBoardView supermarketOrders;
        private OrderBoardView localShopOrders;
        private VisualElement sellBadge;
        private VisualElement boardBubble;
        private PlantStatusView plantStatus;
        private ActionDragController actionDrag;
        private TrayDrag trayDrag;
        private DrawerView buyDrawer;
        private DrawerView sellDrawer;
        private DrawerView nurseryDrawer;
        private NurseryProgressView progress;
        private MarketView market;
        private PromotionPopupView promotion;
        private StockRoomView stockRoom;
        private PlantShopView plantShop;
        private RoomNavigator navigator;
        private RoomBarView roomBar;
        private FreshStartPopupView freshStart;
        private bool debtBeforeFreshStart;
        private AlertStackView alertStack;
        private EventPopupView eventPopup;
        private Label supermarketsEmpty;
        private SimSpeed speedBeforePopup = SimSpeed.Normal;
        private BuyDrawerView buyPlants;
        private EquipmentView equipment;
        private IVisualElementScheduledItem toastHide;

        private int shownDay = -1;
        private Season shownSeason = (Season)(-1);
        private SimSpeed speedBeforePause = SimSpeed.Normal;
        private Rect appliedSafeArea;
        private Vector2 appliedPanelSize;

        public HudModel Model => model;
        public VisualElement Root => root;
        public SlotActionsView SlotActions => slotActions;
        public SlotBubblesView Bubbles => bubbles;
        public OrderBoardView SupermarketOrders => supermarketOrders;
        public OrderBoardView LocalShopOrders => localShopOrders;

        /// <summary>Whether the Sell button's badge and the board's bubble say an order can be filled.</summary>
        public bool ShowsOrderReady => !sellBadge.ClassListContains("hidden");
        public VisualElement OrderBoardBubble => boardBubble;
        public UiPalette Palette => palette;
        public PlantStatusView PlantStatus => plantStatus;
        public ActionDragController ActionDrag => actionDrag;
        public TrayDrag TrayDrag => trayDrag;
        public DrawerView BuyDrawer => buyDrawer;
        public DrawerView SellDrawer => sellDrawer;
        public DrawerView NurseryDrawer => nurseryDrawer;
        public NurseryProgressView Progress => progress;
        public MarketView Market => market;
        public PromotionPopupView Promotion => promotion;
        public StockRoomView StockRoom => stockRoom;
        public PlantShopView PlantShop => plantShop;
        public RoomNavigator Navigator => navigator;
        public RoomBarView RoomBar => roomBar;
        public FreshStartPopupView FreshStart => freshStart;
        public AlertStackView AlertStack => alertStack;
        public EventPopupView EventPopup => eventPopup;
        public string SupermarketsEmptyText => supermarketsEmpty.text;
        public BuyDrawerView BuyPlants => buyPlants;
        public EquipmentView Equipment => equipment;
        public WeekBar WeekBar => weekBar;
        public AccountsCardView Accounts => accounts;
        public HeatingCardView Heating => heating;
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
            seasonIcon = root.Q<GlyphIcon>("season-icon");
            weekBar = new WeekBar(root.Q("week-bar"));
            toast = root.Q<Label>("toast");
            moneyLabel = root.Q<Label>("money");
            priceRiseMark = root.Q("price-rise-mark");

            accounts = new AccountsCardView(root.Q("accounts-card"), nursery, nurseryRunner.Settings);
            heating = new HeatingCardView(root.Q("heating-card"), nursery);
            root.Q<Button>("money-button").clicked += ToggleAccounts;
            root.Q<Button>("heating-button").clicked += ToggleHeating;

            pauseButton = root.Q<Button>("speed-pause");
            normalButton = root.Q<Button>("speed-normal");
            fastButton = root.Q<Button>("speed-fast");
            pauseButton.clicked += TogglePause;
            normalButton.clicked += () => SetSpeed(SimSpeed.Normal);
            fastButton.clicked += () => SetSpeed(SimSpeed.Fast);

            trayDrag = new TrayDrag(interaction, palette, root.Q<GlyphIcon>("drag-ghost"));
            trayDrag.Started += OnDragStarted;
            trayDrag.Ended += OnDragEnded;

            slotActions = new SlotActionsView(root.Q("slot-actions"));
            slotActions.ToStock.clicked += () => MoveShownTray(nursery.TryMoveToStockRoom);
            slotActions.ToShop.clicked += () => MoveShownTray(nursery.TryMoveToShop);
            bubbles = new SlotBubblesView(root.Q("bubble-layer"), interaction.ViewCamera, interaction.Greenhouse.SlotViews);
            plantStatus = new PlantStatusView(root.Q("plant-status"), interaction.ViewCamera, palette);
            actionDrag = new ActionDragController(plantStatus, slotActions, trayDrag, nursery.Glasshouse,
                coord => interaction.Greenhouse.GetSlotView(coord));

            buyDrawer = new DrawerView(root.Q("buy-drawer"), root.Q<Button>("buy-button"), root.Q<Label>("buy-title"));
            buyDrawer.AddTab(root.Q<Button>("buy-tab-plants"), root.Q("buy-plants"), "Plants");
            buyDrawer.AddTab(root.Q<Button>("buy-tab-equipment"), root.Q("buy-equipment"), "Equipment");
            buyPlants = new BuyDrawerView(root.Q("buy-plants"), nurseryRunner.Catalogue, nursery, trayDrag);
            equipment = new EquipmentView(root.Q("buy-equipment"), nursery, nurseryRunner.Upgrades, trayDrag);

            sellDrawer = new DrawerView(root.Q("sell-drawer"), root.Q<Button>("sell-button"), root.Q<Label>("sell-title"));
            sellDrawer.AddTab(root.Q<Button>("sell-tab-supermarkets"), root.Q("sell-supermarkets"), "Supermarkets");
            sellDrawer.AddTab(root.Q<Button>("sell-tab-local"), root.Q("sell-local"), "Local shops");
            sellDrawer.AddTab(root.Q<Button>("sell-tab-market"), root.Q("sell-market"), "Market");
            sellDrawer.AddTab(root.Q<Button>("sell-tab-stock-room"), root.Q("sell-stock-room"), "Stock room");
            sellDrawer.AddTab(root.Q<Button>("sell-tab-my-shop"), root.Q("sell-my-shop"), "My shop");
            supermarketOrders = new OrderBoardView(root.Q("sell-supermarkets"), SalesChannel.Supermarket, nursery, SellOrder);
            localShopOrders = new OrderBoardView(root.Q("sell-local"), SalesChannel.IndependentBuyer, nursery, SellOrder);
            supermarketsEmpty = root.Q<Label>("supermarkets-empty");
            market = new MarketView(root.Q("sell-market"), nursery, SellAtMarket);
            stockRoom = new StockRoomView(root.Q("sell-stock-room"), nursery, tray => ShowMoveResult(nursery.TryMoveStockToShop(tray)));
            plantShop = new PlantShopView(root.Q("sell-my-shop"), nursery, tray => ShowMoveResult(nursery.TryMoveShopToStock(tray)), ShopLockedReason);
            sellBadge = root.Q("sell-badge");

            nurseryDrawer = new DrawerView(root.Q("nursery-drawer"), root.Q<Button>("nursery-button"), root.Q<Label>("nursery-title"));
            nurseryDrawer.AddTab(root.Q<Button>("nursery-tab-progress"), root.Q("nursery-progress"), "Progress");
            nurseryDrawer.AddTab(root.Q<Button>("nursery-tab-reputation"), root.Q("nursery-reputation"), "Reputation");
            progress = new NurseryProgressView(root.Q("nursery-progress"), root.Q("nursery-reputation"), nursery, UpgradeName);
            promotion = new PromotionPopupView(root.Q("promotion"));
            promotion.Closed += ResumeAfterPopup;
            freshStart = new FreshStartPopupView(root.Q("fresh-start"));
            freshStart.Opened += PauseForPopup;
            freshStart.Closed += ResumeAfterPopup;
            freshStart.Confirmed += StartFresh;
            progress.FreshStartButton.clicked += OfferFreshStart;
            eventPopup = new EventPopupView(root.Q("event-popup"), nursery.Events);
            eventPopup.Opened += PauseForPopup;
            eventPopup.Closed += ResumeAfterPopup;
            eventPopup.Chose += OnEventChosen;
            alertStack = new AlertStackView(root.Q("alert-stack"), nursery.Events, IconFor, OpenEvent);
            boardBubble = BuildOrderBoardBubble(root.Q("bubble-layer"));
            navigator = new RoomNavigator(interaction.ViewCamera.GetComponent<GreenhouseCameraFit>(),
                FindObjectsByType<RoomView>(FindObjectsSortMode.None));
            roomBar = new RoomBarView(root.Q("room-bar"), navigator, nursery);

            buyDrawer.Opened += OnDrawerOpened;
            sellDrawer.Opened += OnDrawerOpened;
            nurseryDrawer.Opened += OnDrawerOpened;
            // A press anywhere else on the HUD closes an open drawer; presses on the greenhouse arrive as slot taps.
            root.RegisterCallback<PointerDownEvent>(OnHudPointerDown, TrickleDown.TrickleDown);

            Subscribe();
            RefreshMoney(nursery.Wallet.Balance);
            RefreshOrdersReady();
        }

        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            nursery.Wallet.MoneyChanged += RefreshMoney;
            nursery.OrderFilled += OnOrderFilled;
            nursery.Unlocks.Grown += OnStockGrown;
            nursery.WeekReported += OnWeekReported;
            nursery.Events.Ended += OnEventEnded;
            nursery.Tiers.Promoted += OnPromoted;
            nursery.BecameBust += OnBecameBust;
            nursery.FreshStarted += OnFreshStarted;
            nursery.Calendar.DayStarted += OnDayStarted;
            interaction.SlotTapped += OnSlotTapped;
            interaction.OrderBoardTapped += OpenSellDrawer;
            interaction.RoomTapped += OnRoomTapped;
        }

        private void Unsubscribe()
        {
            if (nursery != null)
            {
                nursery.Wallet.MoneyChanged -= RefreshMoney;
                nursery.OrderFilled -= OnOrderFilled;
                supermarketOrders.Unsubscribe();
                localShopOrders.Unsubscribe();
                nursery.Unlocks.Grown -= OnStockGrown;
                nursery.WeekReported -= OnWeekReported;
                nursery.Events.Ended -= OnEventEnded;
                alertStack.Unsubscribe();
                nursery.Tiers.Promoted -= OnPromoted;
                nursery.BecameBust -= OnBecameBust;
                nursery.FreshStarted -= OnFreshStarted;
                nursery.Calendar.DayStarted -= OnDayStarted;
            }
            if (interaction != null)
            {
                interaction.SlotTapped -= OnSlotTapped;
                interaction.OrderBoardTapped -= OpenSellDrawer;
                interaction.RoomTapped -= OnRoomTapped;
            }
        }

        private void Update()
        {
            if (nursery == null)
                return;

            RefreshDay();
            RefreshSpeedButtons();
            RefreshOrdersReady();
            slotActions.Show(plantStatus.Slot != null ? plantStatus.Slot.Slot : null, nursery);
            plantStatus.Refresh();
            if (buyDrawer.IsOpen)
            {
                buyPlants.Refresh();
                equipment.Refresh();
            }
            bubbles.Refresh();
            alertStack.Refresh(Time.unscaledTime);
            if (heating.IsOpen)
                heating.Refresh();
            if (sellDrawer.IsOpen)
            {
                market.Refresh();
                stockRoom.Refresh();
                plantShop.Refresh();
            }
            if (nurseryDrawer.IsOpen)
                progress.Refresh();
            roomBar.Refresh(OpenDrawer != null);
            supermarketsEmpty.text = nursery.Tiers.SupermarketsOpen
                ? HudText.NewOrdersOnMonday
                : HudText.SupermarketsLocked(HudText.TierName(nursery.Tiers, FirstSupermarketTier()));
            priceRiseMark.EnableInClassList("hidden", !nursery.Energy.IsPriceRise);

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

        private void RefreshMoney(int balance)
        {
            model.MoneyText = HudText.MoneyAmount(balance);
            moneyLabel.EnableInClassList(OverdrawnClass, balance < 0);
            if (accounts.IsOpen)
                accounts.Refresh();
        }

        // ---- Ledger cards ----

        private void ToggleAccounts()
        {
            heating.Close();
            accounts.Toggle();
            // The week's toast points at the accounts, so it has done its job once they're open.
            if (accounts.IsOpen)
                HideToast();
        }

        private void ToggleHeating()
        {
            accounts.Close();
            heating.Toggle();
        }

        private void CloseLedgerCards()
        {
            accounts.Close();
            heating.Close();
        }

        private void OnWeekReported(WeekReport report)
        {
            if (accounts.IsOpen)
                accounts.Refresh();
            ShowToast(HudText.WeekClosed(report));
        }

        private void RefreshDay()
        {
            var day = nursery.Day;
            if (shownDay != day.Day)
            {
                shownDay = day.Day;
                model.WeekText = HudText.Week(nursery.Calendar);
                model.OutsideTemperatureText = HudText.Temperature(nursery.OutsideTemperature);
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

        // ---- Orders ----

        private void SellOrder(Order order)
        {
            if (!nursery.TryFillOrder(order))
                ShowToast($"Not enough ready {order.Species.DisplayName} yet");
        }

        private void OnOrderFilled(Order order)
        {
            var to = order.Channel == SalesChannel.Supermarket ? "the supermarket" : "a local shop";
            ShowToast($"Sold {order.Quantity} {order.Species.DisplayName} to {to} for {HudText.Price(order.Price)}");
        }

        // ---- Stock room and plant shop ----

        private void MoveShownTray(System.Func<SlotCoord, Sim.Rooms.RoomMove> move)
        {
            var slot = plantStatus.Slot?.Slot;
            if (slot?.Tray == null)
                return;
            var result = move(slot.Coord);
            ShowMoveResult(result);
            if (result == Sim.Rooms.RoomMove.Moved)
                plantStatus.Close();
        }

        private void ShowMoveResult(Sim.Rooms.RoomMove result)
        {
            var message = HudText.RoomMoveFailure(result);
            if (message != null)
                ShowToast(message);
            if (sellDrawer.IsOpen)
            {
                stockRoom.Refresh();
                plantShop.Refresh();
            }
        }

        private const int StockRoomTab = 3;
        private const int MyShopTab = 4;

        // The first tap on a room brings it to the middle of the screen; a tap on the room in view opens its page.
        private void OnRoomTapped(RoomKind kind)
        {
            var view = RoomNavigator.ViewOf(kind);
            if (navigator.Has(view) && navigator.Current != view)
            {
                CloseDrawersAndCards();
                plantStatus.Close();
                navigator.GoTo(view);
            }
            else
                OpenRoomPage(kind);
        }

        private void OpenRoomPage(RoomKind kind)
        {
            if (!sellDrawer.IsOpen)
                sellDrawer.Open();
            sellDrawer.SelectTab(kind == RoomKind.StockRoom ? StockRoomTab : MyShopTab);
        }

        private string ShopLockedReason()
        {
            foreach (var upgrade in nurseryRunner.Upgrades)
            {
                if (upgrade == null || nursery.Upgrades.IsTierAllowed(upgrade))
                    continue;
                foreach (var modifier in upgrade.Modifiers)
                    if (modifier.Effect == Sim.Upgrades.UpgradeEffect.PlantShop)
                        return HudText.ShopLocked(HudText.TierName(nursery.Tiers, upgrade.Tier));
            }
            return HudText.ShopBuyIt;
        }

        // ---- Market ----

        private void SellAtMarket(SlotCoord coord)
        {
            var slot = nursery.Glasshouse.GetSlot(coord);
            var species = slot?.Tray?.Species;
            var money = nursery.Wallet.Balance;
            var sold = nursery.Market.TrySell(coord, int.MaxValue);
            if (sold > 0)
                ShowToast(HudText.MarketSold(sold, species.DisplayName, nursery.Wallet.Balance - money));
            market.Refresh();
        }

        private void OnDayStarted()
        {
            if (nursery.Calendar.Weekday == Weekday.Saturday && nursery.Market.PlantsLeft > 0)
                ShowToast(HudText.MarketDay(nursery.Market.PlantsLeft));
        }

        // ---- Tiers ----

        private string UpgradeName(string id)
        {
            foreach (var upgrade in nurseryRunner.Upgrades)
                if (upgrade != null && upgrade.Id == id)
                    return upgrade.DisplayName;
            return id;
        }

        private int FirstSupermarketTier()
        {
            foreach (var tier in nursery.Tiers.All)
                if (tier.OpensSupermarkets)
                    return tier.Number;
            return 0;
        }

        private void OnPromoted(Sim.Progression.ITierDefinition tier)
        {
            var species = new List<string>();
            foreach (var each in nursery.Supplier.Catalogue)
                if (each.Tier == tier.Number)
                    species.Add(each.DisplayName);
            var upgrades = new List<string>();
            foreach (var each in nurseryRunner.Upgrades)
                if (each != null && each.Tier == tier.Number)
                    upgrades.Add(each.DisplayName);

            promotion.Open(HudText.Promoted(tier.DisplayName), new[]
            {
                (HudText.NowSelling, string.Join(", ", species)),
                (HudText.NowEquipment, string.Join(", ", upgrades)),
                (HudText.NowSupermarketsHeading, tier.OpensSupermarkets ? HudText.NowSupermarkets : ""),
            });
            PauseForPopup();
        }

        // ---- Fresh Start ----

        private void OfferFreshStart()
        {
            if (nurseryDrawer.IsOpen)
                nurseryDrawer.Close();
            freshStart.Open(nursery.IsBust, nursery.Wallet.IsOverdrawn, nursery.FreshStartReputationLoss);
        }

        private void OnBecameBust()
        {
            if (!freshStart.IsOpen)
                OfferFreshStart();
        }

        private void StartFresh()
        {
            debtBeforeFreshStart = nursery.Wallet.IsOverdrawn;
            nursery.FreshStart();
        }

        private void OnFreshStarted()
        {
            plantStatus.Close();
            ShowToast(debtBeforeFreshStart ? HudText.FreshStartedDebtFree : HudText.FreshStarted);
            debtBeforeFreshStart = false;
        }

        // ---- Popups ----

        private bool IsPopupOpen => promotion.IsOpen || eventPopup.IsOpen || freshStart.IsOpen;

        private void PauseForPopup()
        {
            var clock = runner.Simulation.Clock;
            if (clock.Speed != SimSpeed.Paused)
                speedBeforePopup = clock.Speed;
            clock.Speed = SimSpeed.Paused;
            RefreshSpeedButtons();
        }

        private void ResumeAfterPopup()
        {
            if (IsPopupOpen)
                return;
            var clock = runner.Simulation.Clock;
            if (clock.Speed == SimSpeed.Paused)
                clock.Speed = speedBeforePopup;
            RefreshSpeedButtons();
        }

        // ---- Events ----

        private static Glyph IconFor(IEventDefinition definition) =>
            definition is Game.Events.EventDefinition asset ? asset.Icon : Glyph.Leaf;

        private void OpenEvent(ActiveEvent offered)
        {
            if (offered.IsOpen && !promotion.IsOpen && !freshStart.IsOpen)
                eventPopup.Open(offered, IconFor(offered.Definition));
        }

        private void OnEventChosen(ActiveEvent offered, EventChoiceResult result)
        {
            if (result == EventChoiceResult.NoRoom)
                ShowToast(HudText.EventNoRoom);
            else if (result == EventChoiceResult.NotEnoughMoney)
                ShowToast(HudText.Failure(SlotActionResult.NotEnoughMoney, default));
        }

        private void OnEventEnded(ActiveEvent ended)
        {
            if (ended.State == ActiveEventState.Missed && !ended.IsWarning)
                ShowToast(HudText.EventMissed(ended.Definition.DisplayName));
        }

        private void OpenSellDrawer()
        {
            if (!sellDrawer.IsOpen)
                sellDrawer.Open();
        }

        private static VisualElement BuildOrderBoardBubble(VisualElement layer)
        {
            var bubble = new VisualElement { name = "order-board-bubble", pickingMode = PickingMode.Ignore };
            bubble.AddToClassList(SlotBubblesView.BubbleClass);
            bubble.AddToClassList("bubble--order-ready");
            bubble.AddToClassList("hidden");
            var circle = new VisualElement { pickingMode = PickingMode.Ignore };
            circle.AddToClassList("bubble__circle");
            circle.Add(new GlyphIcon { Glyph = Glyph.Coin, pickingMode = PickingMode.Ignore });
            bubble.Add(circle);
            bubble.Add(new BubbleTail());
            layer.Add(bubble);
            return bubble;
        }

        /// <summary>
        /// Lights the Sell button's badge and the board's bubble while any order can be filled. Polled, because trays
        /// becoming ready to sell changes it as much as orders arriving.
        /// </summary>
        private void RefreshOrdersReady()
        {
            supermarketOrders.Refresh();
            localShopOrders.Refresh();
            var ready = supermarketOrders.AnyReady || localShopOrders.AnyReady;
            sellBadge.EnableInClassList("hidden", !ready);

            var showBubble = ready && orderBoardProp != null;
            boardBubble.EnableInClassList("hidden", !showBubble);
            if (!showBubble)
                return;

            var screen = interaction.ViewCamera.WorldToScreenPoint(orderBoardProp.BubblePosition);
            var visible = screen.z > 0 && boardBubble.panel != null;
            boardBubble.EnableInClassList("hidden", !visible);
            if (!visible)
                return;
            var panelPoint = UiHitTest.ScreenToPanel(boardBubble.panel, screen);
            boardBubble.style.left = panelPoint.x;
            boardBubble.style.top = panelPoint.y;
        }

        // ---- Drawers and drags ----

        private void OnDrawerOpened(DrawerView opened)
        {
            foreach (var drawer in new[] { buyDrawer, sellDrawer, nurseryDrawer })
                if (drawer != opened)
                    drawer.Close();
            if (opened == nurseryDrawer)
                progress.Refresh();
            if (opened == sellDrawer)
                market.Refresh();
            plantStatus.Close();
            CloseLedgerCards();
            if (opened == buyDrawer)
            {
                buyPlants.Refresh();
                equipment.Refresh();
            }
        }

        private void OnHudPointerDown(PointerDownEvent evt)
        {
            var target = evt.target as VisualElement;
            if (buyDrawer.IsOpen && !buyDrawer.Owns(target))
                buyDrawer.Close();
            if (sellDrawer.IsOpen && !sellDrawer.Owns(target))
                sellDrawer.Close();
            if (nurseryDrawer.IsOpen && !nurseryDrawer.Owns(target))
                nurseryDrawer.Close();
            if (accounts.IsOpen && !OwnsOrOpens(accounts.Element, "money-button", target))
                accounts.Close();
            if (heating.IsOpen && !OwnsOrOpens(heating.Element, "heating-button", target))
                heating.Close();
        }

        // The card's own button is left to toggle it, so a press there doesn't close it only for the click to reopen it.
        private bool OwnsOrOpens(VisualElement card, string buttonName, VisualElement target)
        {
            var button = root.Q(buttonName);
            for (var element = target; element != null; element = element.parent)
                if (element == card || element == button)
                    return true;
            return false;
        }

        private DrawerView OpenDrawer => buyDrawer.IsOpen ? buyDrawer : sellDrawer.IsOpen ? sellDrawer : nurseryDrawer.IsOpen ? nurseryDrawer : null;

        // Stock and sales are dragged out of a drawer: it steps aside so the benches are clear to drop on.
        private void OnDragStarted(ITrayDrop payload)
        {
            OpenDrawer?.HideForDrag();
            if (payload is IHintedDrop hinted)
                foreach (var view in interaction.Greenhouse.SlotViews)
                    if (hinted.Hints(view.Slot))
                        view.ShowDropHint(palette.TenderSpringShoot);
        }

        private void OnDragEnded(ITrayDrop payload, BenchSlotView target, SlotActionResult? result)
        {
            if (payload is IHintedDrop)
                foreach (var view in interaction.Greenhouse.SlotViews)
                    view.HideDropHint();

            var drawer = OpenDrawer;
            if (drawer != null && drawer.IsHiddenForDrag)
            {
                // A drop that did something closes the drawer; a cancelled one puts it back to try again.
                drawer.Close();
                if (!result.HasValue)
                    drawer.Open();
            }

            if (result == SlotActionResult.UpgradeFitted && payload is BenchUpgradeDrop fitted)
                ShowToast(HudText.UpgradeFitted(fitted.Upgrade.DisplayName));
            else if (result.HasValue)
                ShowFailure(result.Value, payload is StockDrop stock ? stock.Choice : StockChoice.None);
        }

        private void OnStockGrown(ISpeciesDefinition species, GrowthStage stage)
        {
            // Young plants of a species with no seed stage were on sale from the start, so there's nothing to announce.
            if (stage == StockUnlocks.StageNeededFor(StockKind.Plug) && species.CanPropagateFrom(PropagationSource.Seed))
                AnnounceUnlock(species, StockKind.Plug);
            if (stage == StockUnlocks.StageNeededFor(StockKind.MotherPlant))
                AnnounceUnlock(species, StockKind.MotherPlant);
        }

        private void AnnounceUnlock(ISpeciesDefinition species, StockKind kind)
        {
            if (StockDrop.CostFor(species, kind) >= 0)
                ShowToast(HudText.Unlocked(species.DisplayName, kind));
        }

        // ---- Greenhouse taps and feedback ----

        private void OnSlotTapped(BenchSlotView slotView)
        {
            CloseDrawersAndCards();
            if (slotView == null)
            {
                plantStatus.Close();
                return;
            }
            navigator.GoTo(NurseryView.Glasshouse);
            plantStatus.Open(slotView);
        }

        private void CloseDrawersAndCards()
        {
            buyDrawer.Close();
            sellDrawer.Close();
            nurseryDrawer.Close();
            CloseLedgerCards();
        }

        private void ShowFailure(SlotActionResult result, StockChoice stock)
        {
            var message = HudText.Failure(result, stock);
            if (message != null)
                ShowToast(message);
        }

        private void HideToast()
        {
            toastHide?.Pause();
            toast.RemoveFromClassList(ToastVisibleClass);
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
