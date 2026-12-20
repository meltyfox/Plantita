using System.Collections.Generic;
using System.Linq;
using Plantita.Game.Hud.Drag;
using Plantita.Game.Plants;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Drawers
{
    /// <summary>
    /// The Buy drawer's Plants page: one row per species, lowest unlock tier first and cheapest first within a tier, each
    /// with a card per way to buy it (seed, young plants, mature plant). Hold a card and drag it onto an empty slot to buy.
    /// A card that isn't unlocked yet shows a lock and can't be dragged; one the player can't afford shows its price in red.
    /// </summary>
    public sealed class BuyDrawerView
    {
        public const string CardClass = "buy-card";
        private const string LockedClass = "buy-card--locked";
        private const string CantAffordClass = "buy-card--cant-afford";
        private const string TierLockedClass = "buy-card--tier-locked";

        private static readonly StockKind[] Kinds = { StockKind.Seed, StockKind.Plug, StockKind.MotherPlant };

        private readonly Nursery nursery;
        private readonly List<Card> cards = new List<Card>();

        private sealed class Card
        {
            public SpeciesDefinition Species;
            public StockKind Kind;
            public int Cost;
            public VisualElement Element;
            public GlyphIcon Icon;
            public Label Price;
            public bool? ShownLocked;
            public bool? ShownTierLocked;
            public bool? ShownCantAfford;
        }

        public BuyDrawerView(VisualElement plantsPage, IEnumerable<SpeciesDefinition> catalogue, Nursery nursery, TrayDrag drag)
        {
            this.nursery = nursery;
            var list = plantsPage is ScrollView scroll ? scroll.contentContainer : plantsPage;
            list.Clear();

            foreach (var species in SortForSale(catalogue))
            {
                var row = new VisualElement { name = $"buy-{species.name}" };
                row.AddToClassList("buy-row");

                var header = new VisualElement();
                header.AddToClassList("buy-row__header");
                var icon = new VisualElement();
                icon.AddToClassList("species-icon");
                if (species.Icon != null)
                    icon.style.backgroundImage = new StyleBackground(species.Icon);
                header.Add(icon);
                var name = new Label(species.DisplayName);
                name.AddToClassList("buy-row__name");
                header.Add(name);
                row.Add(header);

                var cardRow = new VisualElement();
                cardRow.AddToClassList("buy-row__cards");
                foreach (var kind in Kinds)
                {
                    var cost = StockDrop.CostFor(species, kind);
                    if (cost < 0)
                        continue;

                    var card = BuildCard(species, kind, cost);
                    cardRow.Add(card.Element);
                    cards.Add(card);
                    var captured = card;
                    drag.RegisterSource(card.Element, () => IsUnlocked(captured) ? new StockDrop(captured.Species, captured.Kind, nursery) : null);
                }
                row.Add(cardRow);
                list.Add(row);
            }
        }

        /// <summary>Lowest tier first, then the cheapest way in.</summary>
        public static IEnumerable<SpeciesDefinition> SortForSale(IEnumerable<SpeciesDefinition> catalogue) => catalogue
            .OrderBy(s => s.Tier)
            .ThenBy(s => Kinds.Select(k => StockDrop.CostFor(s, k)).Where(c => c >= 0).DefaultIfEmpty(int.MaxValue).Min());

        public VisualElement CardFor(SpeciesDefinition species, StockKind kind) =>
            cards.Find(c => c.Species == species && c.Kind == kind)?.Element;

        public IEnumerable<SpeciesDefinition> RowOrder => cards.Select(c => c.Species).Distinct();

        public static bool IsLocked(VisualElement card) => card.ClassListContains(LockedClass);

        /// <summary>Called every frame while the drawer is open: locks and affordability change with play.</summary>
        public void Refresh()
        {
            var money = nursery.Wallet.Money;
            foreach (var card in cards)
            {
                var locked = !IsUnlocked(card);
                var tierLocked = !nursery.Supplier.IsTierAllowed(card.Species);
                if (card.ShownLocked != locked || card.ShownTierLocked != tierLocked)
                {
                    card.ShownLocked = locked;
                    card.ShownTierLocked = tierLocked;
                    card.Element.EnableInClassList(LockedClass, locked);
                    card.Element.EnableInClassList(TierLockedClass, tierLocked);
                    card.Icon.Glyph = locked ? Glyph.Lock : StockDrop.GlyphFor(card.Kind);
                    card.Price.text = tierLocked ? HudText.TierLockedPrice(card.Species.Tier)
                        : locked ? HudText.LockedPrice
                        : HudText.Price(card.Cost);
                    card.Element.tooltip = tierLocked
                        ? HudText.TierLockedTooltip(card.Species.DisplayName, HudText.TierName(nursery.Tiers, card.Species.Tier))
                        : locked ? HudText.UnlockTooltip(card.Species.DisplayName, card.Kind)
                        : $"Hold and drag onto an empty tray to buy {HudText.StockKind(card.Kind)}";
                }

                var cantAfford = !locked && money < card.Cost;
                if (card.ShownCantAfford != cantAfford)
                {
                    card.ShownCantAfford = cantAfford;
                    card.Element.EnableInClassList(CantAffordClass, cantAfford);
                }
            }
        }

        private bool IsUnlocked(Card card) => nursery.Supplier.IsUnlocked(card.Species, card.Kind);

        private static Card BuildCard(SpeciesDefinition species, StockKind kind, int cost)
        {
            var element = new VisualElement { name = $"buy-{species.name}-{kind.ToString().ToLowerInvariant()}" };
            element.AddToClassList(CardClass);
            var icon = new GlyphIcon { Glyph = StockDrop.GlyphFor(kind) };
            icon.AddToClassList("buy-card__icon");
            element.Add(icon);
            var label = new Label(HudText.StockCardName(kind)) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("buy-card__kind");
            element.Add(label);
            var price = new Label(HudText.Price(cost)) { pickingMode = PickingMode.Ignore };
            price.AddToClassList("buy-card__price");
            element.Add(price);
            return new Card { Species = species, Kind = kind, Cost = cost, Element = element, Icon = icon, Price = price };
        }
    }
}
