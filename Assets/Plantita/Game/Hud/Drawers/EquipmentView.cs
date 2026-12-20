using System.Collections.Generic;
using System.Linq;
using Plantita.Game.Hud.Drag;
using Plantita.Game.Upgrades;
using Plantita.Sim;
using Plantita.Sim.Upgrades;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Drawers
{
    /// <summary>
    /// The Buy drawer's Equipment tab: a group of cards per upgrade category, with bench space first under Benches.
    /// Tapping a card shows what it does underneath, with a Buy button for nursery-wide upgrades. Bench space and bench
    /// upgrades are held and dragged onto the bench instead: bench space onto empty floor, a bench upgrade onto any slot of
    /// the bench it should fit.
    /// </summary>
    public sealed class EquipmentView
    {
        public const string BenchesCategory = "Benches";

        private const string CantAffordClass = "buy-card--cant-afford";
        private const string OwnedClass = "buy-card--owned";
        private const string SelectedClass = "buy-card--selected";
        private const string LockedClass = "buy-card--locked";
        private const string TierLockedClass = "buy-card--tier-locked";
        private const string HiddenClass = "hidden";

        private readonly Nursery nursery;
        private readonly Label benchSpacePrice;
        private readonly List<UpgradeCard> cards = new List<UpgradeCard>();
        private readonly VisualElement detail;
        private readonly Label detailName;
        private readonly Label detailText;
        private readonly Button detailAction;
        private int shownBenchSpacePrice = -1;
        private bool selectedBenchSpace;

        private sealed class UpgradeCard
        {
            public UpgradeDefinition Upgrade;
            public VisualElement Element;
            public Label Price;
            public GlyphIcon Icon;
        }

        public EquipmentView(VisualElement page, Nursery nursery, IEnumerable<UpgradeDefinition> upgrades, TrayDrag drag)
        {
            this.nursery = nursery;
            var list = page.Q<ScrollView>("equipment-list").contentContainer;
            list.Clear();
            detail = page.Q("equipment-detail");
            detailName = page.Q<Label>("equipment-detail-name");
            detailText = page.Q<Label>("equipment-detail-text");
            detailAction = page.Q<Button>("equipment-detail-action");
            detailAction.clicked += OnDetailAction;

            var available = (upgrades ?? Enumerable.Empty<UpgradeDefinition>())
                .Where(upgrade => upgrade != null && nursery.Upgrades.Catalogue.Contains(upgrade)).ToList();
            var categories = new List<string> { BenchesCategory };
            foreach (var upgrade in available)
                if (!categories.Contains(upgrade.Category))
                    categories.Add(upgrade.Category);

            foreach (var category in categories)
            {
                var cardRow = AddGroup(list, category);

                if (category == BenchesCategory)
                {
                    BenchSpaceCard = BuildCard("buy-bench-space", Glyph.BenchSpace, "Bench space", out benchSpacePrice);
                    BenchSpaceCard.tooltip = "Hold and drag onto an empty space on the bench to buy it";
                    cardRow.Add(BenchSpaceCard);
                    drag.RegisterSource(BenchSpaceCard, () => nursery.HasBenchSlotsToBuy ? new BenchSpaceDrop(nursery) : null);
                    OnTap(BenchSpaceCard, drag, () => SelectBenchSpace());
                }

                foreach (var upgrade in available.Where(u => u.Category == category))
                {
                    var card = new UpgradeCard { Upgrade = upgrade };
                    card.Element = BuildCard($"upgrade-{upgrade.Id}", upgrade.Icon, upgrade.DisplayName, out card.Price);
                    card.Icon = card.Element.Q<GlyphIcon>();
                    card.Element.tooltip = upgrade.Description;
                    cardRow.Add(card.Element);
                    cards.Add(card);
                    if (upgrade.Scope == UpgradeScope.Bench)
                        drag.RegisterSource(card.Element, () =>
                            FreeBenches(upgrade) > 0 && nursery.Upgrades.IsTierAllowed(upgrade) ? new BenchUpgradeDrop(upgrade, nursery) : null);
                    OnTap(card.Element, drag, () => Select(upgrade));
                }
            }

            Refresh();
        }

        public VisualElement BenchSpaceCard { get; }
        public string PriceText => benchSpacePrice.text;

        /// <summary>The upgrade whose details show under the cards, or null.</summary>
        public UpgradeDefinition Selected { get; private set; }

        public bool ShowsDetail => !detail.ClassListContains(HiddenClass);
        public Button DetailAction => detailAction;
        public string DetailText => detailText.text;

        public VisualElement CardFor(UpgradeDefinition upgrade) => cards.FirstOrDefault(c => c.Upgrade == upgrade)?.Element;
        public string PriceTextFor(UpgradeDefinition upgrade) => cards.FirstOrDefault(c => c.Upgrade == upgrade)?.Price.text;

        public void Select(UpgradeDefinition upgrade)
        {
            Selected = upgrade;
            selectedBenchSpace = false;
            Refresh();
        }

        public void Refresh()
        {
            RefreshBenchSpace();
            foreach (var card in cards)
                RefreshCard(card);
            RefreshDetail();
        }

        private void RefreshBenchSpace()
        {
            var anyLeft = nursery.HasBenchSlotsToBuy;
            BenchSpaceCard.EnableInClassList(OwnedClass, !anyLeft);
            BenchSpaceCard.EnableInClassList(SelectedClass, Selected == null && selectedBenchSpace);
            if (!anyLeft)
            {
                benchSpacePrice.text = HudText.AllBenches;
                shownBenchSpacePrice = -1;
                BenchSpaceCard.RemoveFromClassList(CantAffordClass);
                return;
            }

            var next = nursery.NextBenchSlotPrice;
            if (next != shownBenchSpacePrice)
            {
                shownBenchSpacePrice = next;
                benchSpacePrice.text = HudText.Price(next);
            }
            BenchSpaceCard.EnableInClassList(CantAffordClass, nursery.Wallet.Money < next);
        }

        private void RefreshCard(UpgradeCard card)
        {
            var upgrade = card.Upgrade;
            var tierLocked = !nursery.Upgrades.IsTierAllowed(upgrade);
            card.Element.EnableInClassList(LockedClass, tierLocked);
            card.Element.EnableInClassList(TierLockedClass, tierLocked);
            card.Element.EnableInClassList(SelectedClass, Selected == upgrade);
            card.Icon.Glyph = tierLocked ? Glyph.Lock : upgrade.Icon;
            if (tierLocked)
            {
                card.Price.text = HudText.TierLockedPrice(upgrade.Tier);
                card.Element.RemoveFromClassList(OwnedClass);
                card.Element.RemoveFromClassList(CantAffordClass);
                return;
            }

            bool done;
            if (upgrade.Scope == UpgradeScope.Bench)
            {
                done = FreeBenches(upgrade) == 0;
                card.Price.text = done ? HudText.AllBenches : HudText.Price(upgrade.Price);
            }
            else
            {
                done = nursery.Upgrades.Owns(upgrade);
                card.Price.text = done ? HudText.Owned : HudText.UpgradePrice(upgrade.Price, upgrade.WeeklyCost);
            }

            card.Element.EnableInClassList(OwnedClass, done);
            card.Element.EnableInClassList(CantAffordClass, !done && nursery.Wallet.Money < upgrade.Price);
        }

        private void SelectBenchSpace()
        {
            Selected = null;
            selectedBenchSpace = true;
            Refresh();
        }

        private void RefreshDetail()
        {
            var upgrade = Selected;
            if (upgrade == null && !selectedBenchSpace)
            {
                detail.AddToClassList(HiddenClass);
                return;
            }
            detail.RemoveFromClassList(HiddenClass);

            if (upgrade == null)
            {
                detailName.text = "Bench space";
                detailText.text = HudText.BenchSpaceDetail;
                detailAction.AddToClassList(HiddenClass);
                return;
            }

            detailName.text = upgrade.DisplayName;
            if (!nursery.Upgrades.IsTierAllowed(upgrade))
            {
                detailText.text = $"{upgrade.Description} {HudText.TierLockedTooltip("it", HudText.TierName(nursery.Tiers, upgrade.Tier))}.";
                detailAction.AddToClassList(HiddenClass);
                return;
            }

            if (upgrade.Scope == UpgradeScope.Bench)
            {
                var benches = nursery.Glasshouse.Depth;
                detailText.text = $"{upgrade.Description} {HudText.BenchesFitted(benches - FreeBenches(upgrade), benches)} {HudText.FitByDragging}";
                detailAction.AddToClassList(HiddenClass);
                return;
            }

            detailText.text = upgrade.Description;
            var owned = nursery.Upgrades.Owns(upgrade);
            var canStop = owned && upgrade.WeeklyCost > 0;
            detailAction.EnableInClassList(HiddenClass, owned && !canStop);
            detailAction.text = canStop ? HudText.StopUpgrade : HudText.BuyUpgrade(upgrade.Price, upgrade.WeeklyCost);
            detailAction.SetEnabled(canStop || nursery.Wallet.Money >= upgrade.Price);
        }

        private void OnDetailAction()
        {
            var upgrade = Selected;
            if (upgrade == null || upgrade.Scope != UpgradeScope.Nursery)
                return;

            if (nursery.Upgrades.Owns(upgrade))
                nursery.Upgrades.TryEnd(upgrade);
            else
                nursery.Upgrades.TryBuy(upgrade);
            Refresh();
        }

        private int FreeBenches(UpgradeDefinition upgrade)
        {
            var free = 0;
            for (var bench = 0; bench < nursery.Glasshouse.Depth; bench++)
                if (!nursery.Upgrades.IsFitted(upgrade, bench))
                    free++;
            return free;
        }

        private static VisualElement AddGroup(VisualElement list, string category)
        {
            var group = new VisualElement { name = $"equipment-{category.ToLowerInvariant()}" };
            group.AddToClassList("buy-row");
            var header = new VisualElement();
            header.AddToClassList("buy-row__header");
            var name = new Label(category);
            name.AddToClassList("buy-row__name");
            header.Add(name);
            group.Add(header);
            var cardRow = new VisualElement();
            cardRow.AddToClassList("buy-row__cards");
            cardRow.AddToClassList("buy-row__cards--wrap");
            group.Add(cardRow);
            list.Add(group);
            return cardRow;
        }

        private static VisualElement BuildCard(string name, Glyph glyph, string title, out Label price)
        {
            var card = new VisualElement { name = name };
            card.AddToClassList(BuyDrawerView.CardClass);
            card.AddToClassList("buy-card--upgrade");
            var icon = new GlyphIcon { Glyph = glyph };
            icon.AddToClassList("buy-card__icon");
            card.Add(icon);
            var label = new Label(title) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("buy-card__kind");
            card.Add(label);
            price = new Label { pickingMode = PickingMode.Ignore };
            price.AddToClassList("buy-card__price");
            card.Add(price);
            return card;
        }

        // A tap is a press and release without a drag: a drag that ends over the card again stops its release first.
        private static void OnTap(VisualElement card, TrayDrag drag, System.Action tapped)
        {
            card.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!evt.isPropagationStopped && !drag.IsDragging)
                    tapped();
            });
        }
    }
}
