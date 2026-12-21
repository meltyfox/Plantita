using System;
using System.Collections.Generic;
using Plantita.Game.Plants;
using Plantita.Sim.Plants;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Rooms
{
    /// <summary>
    /// A list of cards, one per tray on a room's shelves: species, count, stars, a detail line such as its price or how
    /// long it stays prime, and one button that moves it elsewhere.
    /// </summary>
    public sealed class RoomTrayList
    {
        private readonly VisualElement list;
        private readonly string buttonText;
        private readonly Action<Tray> onButton;
        private readonly Func<Tray, string> detail;
        private readonly Dictionary<Tray, Card> cards = new Dictionary<Tray, Card>();

        private sealed class Card
        {
            public VisualElement Element;
            public Label Title;
            public Label Detail;
            public VisualElement Stars;
            public Button Move;
        }

        public RoomTrayList(VisualElement list, string buttonText, Action<Tray> onButton, Func<Tray, string> detail)
        {
            this.list = list;
            this.buttonText = buttonText;
            this.onButton = onButton;
            this.detail = detail;
        }

        public int Count => cards.Count;
        public Button ButtonFor(Tray tray) => cards.TryGetValue(tray, out var card) ? card.Move : null;
        public string DetailFor(Tray tray) => cards.TryGetValue(tray, out var card) ? card.Detail.text : null;

        /// <summary>Shows these trays, in order; canMove enables each card's button.</summary>
        public void Show(IReadOnlyList<Tray> trays, bool canMove)
        {
            var seen = new HashSet<Tray>();
            for (var i = 0; i < trays.Count; i++)
            {
                var tray = trays[i];
                seen.Add(tray);
                if (!cards.TryGetValue(tray, out var card))
                {
                    card = Build(tray);
                    cards.Add(tray, card);
                }
                if (list.IndexOf(card.Element) != i)
                    list.Insert(Math.Min(i, list.childCount), card.Element);
                Fill(card, tray, canMove);
            }

            var gone = new List<Tray>();
            foreach (var pair in cards)
                if (!seen.Contains(pair.Key))
                    gone.Add(pair.Key);
            foreach (var tray in gone)
            {
                cards[tray].Element.RemoveFromHierarchy();
                cards.Remove(tray);
            }
        }

        private void Fill(Card card, Tray tray, bool canMove)
        {
            card.Title.text = $"{tray.Species.DisplayName} ×{tray.Count}";
            card.Detail.text = detail(tray);
            StarRow.Show(card.Stars, tray.QualityStars);
            card.Move.SetEnabled(canMove);
        }

        private Card Build(Tray tray)
        {
            var card = new Card { Element = new VisualElement() };
            card.Element.AddToClassList("order-card");
            card.Element.AddToClassList("order-card--ready");
            card.Element.AddToClassList("room-card");

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("species-icon");
            if (tray.Species is SpeciesDefinition species && species.Icon != null)
                icon.style.backgroundImage = new StyleBackground(species.Icon);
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
            card.Detail = new Label();
            card.Detail.AddToClassList("order-card__price");
            card.Detail.AddToClassList("room-card__detail");
            details.Add(card.Detail);
            body.Add(details);
            card.Element.Add(body);

            card.Move = new Button(() => onButton(tray)) { name = "move", focusable = false };
            card.Move.AddToClassList("order-card__sell");
            var label = new Label(buttonText) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("order-card__sell-label");
            card.Move.Add(label);
            card.Element.Add(card.Move);
            return card;
        }
    }
}
