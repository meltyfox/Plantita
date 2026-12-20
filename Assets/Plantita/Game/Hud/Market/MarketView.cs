using System.Collections.Generic;
using Plantita.Game.Plants;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Market
{
    /// <summary>
    /// The Sell drawer's Market page: how many plants the market will still take this week, and a card per ready tray
    /// with what its plants fetch and a Sell button for as many as the market will take.
    /// </summary>
    public sealed class MarketView
    {
        private readonly Nursery nursery;
        private readonly Label header;
        private readonly Label empty;
        private readonly VisualElement list;
        private readonly System.Action<SlotCoord> sell;
        private readonly Dictionary<SlotCoord, Card> cards = new Dictionary<SlotCoord, Card>();

        private sealed class Card
        {
            public VisualElement Element;
            public Label Title;
            public Label Price;
            public VisualElement Stars;
            public Button Sell;
            public Label SellLabel;
        }

        public MarketView(VisualElement page, Nursery nursery, System.Action<SlotCoord> sell)
        {
            this.nursery = nursery;
            this.sell = sell;
            header = page.Q<Label>("market-header");
            empty = page.Q<Label>("market-empty");
            list = page.Q("market-list");
            Refresh();
        }

        public string HeaderText => header.text;
        public int CardCount => cards.Count;
        public Button SellButtonFor(SlotCoord coord) => cards.TryGetValue(coord, out var card) ? card.Sell : null;

        /// <summary>Called while the Sell drawer is open: trays become ready and sell out as the days pass.</summary>
        public void Refresh()
        {
            var market = nursery.Market;
            header.text = HudText.MarketLeft(market.PlantsLeft);

            var seen = new HashSet<SlotCoord>();
            foreach (var slot in nursery.Glasshouse.Slots)
            {
                if (slot.Tray == null || !slot.Tray.IsReadyToSell)
                    continue;
                seen.Add(slot.Coord);
                if (!cards.TryGetValue(slot.Coord, out var card))
                {
                    card = Build(slot.Coord);
                    cards.Add(slot.Coord, card);
                    list.Add(card.Element);
                }
                Show(card, slot);
            }

            var gone = new List<SlotCoord>();
            foreach (var pair in cards)
                if (!seen.Contains(pair.Key))
                    gone.Add(pair.Key);
            foreach (var coord in gone)
            {
                cards[coord].Element.RemoveFromHierarchy();
                cards.Remove(coord);
            }

            empty.EnableInClassList("hidden", cards.Count > 0);
        }

        private void Show(Card card, BenchSlot slot)
        {
            var tray = slot.Tray;
            card.Title.text = $"{tray.Species.DisplayName} ×{tray.Count}";
            StarRow.Show(card.Stars, tray.QualityStars);
            var sellable = nursery.Market.SellableFrom(slot);
            card.Price.text = sellable > 0 ? HudText.Price(nursery.Market.PriceFor(tray, sellable)) : "";
            card.SellLabel.text = HudText.MarketSell(System.Math.Max(sellable, 1));
            card.Sell.SetEnabled(sellable > 0);

            var icon = card.Element.Q(className: "species-icon");
            if (tray.Species is SpeciesDefinition species && species.Icon != null)
                icon.style.backgroundImage = new StyleBackground(species.Icon);
        }

        private Card Build(SlotCoord coord)
        {
            var card = new Card { Element = new VisualElement { name = $"market-{coord.X}-{coord.Z}" } };
            card.Element.AddToClassList("order-card");
            card.Element.AddToClassList("order-card--ready");

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("species-icon");
            card.Element.Add(icon);

            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("order-card__body");
            card.Title = new Label();
            card.Title.AddToClassList("order-card__title");
            body.Add(card.Title);
            var details = new VisualElement();
            details.AddToClassList("order-card__row");
            card.Stars = new VisualElement();
            card.Stars.AddToClassList("stars");
            card.Stars.AddToClassList("stars--small");
            for (var i = 0; i < 3; i++)
            {
                var star = new GlyphIcon { Glyph = Glyph.Star };
                star.AddToClassList("star");
                card.Stars.Add(star);
            }
            details.Add(card.Stars);
            card.Price = new Label();
            card.Price.AddToClassList("order-card__price");
            details.Add(card.Price);
            body.Add(details);
            card.Element.Add(body);

            card.Sell = new Button(() => sell(coord)) { name = "sell", focusable = false };
            card.Sell.AddToClassList("order-card__sell");
            card.SellLabel = new Label { pickingMode = PickingMode.Ignore };
            card.SellLabel.AddToClassList("order-card__sell-label");
            card.Sell.Add(card.SellLabel);
            card.Element.Add(card.Sell);
            return card;
        }
    }
}
