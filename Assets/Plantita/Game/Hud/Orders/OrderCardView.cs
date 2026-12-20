using Plantita.Game.Plants;
using Plantita.Sim;
using Plantita.Sim.Sales;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Orders
{
    /// <summary>
    /// One order on the board: the plant, how many, the minimum stars and what it pays, with whether the ready trays
    /// can fill it. Sell fills it in one go and only lights up once they can; the bin takes it off the board.
    /// Styled as a printed order form.
    /// </summary>
    public sealed class OrderCardView
    {
        public const string CardClass = "order-card";
        private const string ReadyClass = "order-card--ready";

        private readonly Nursery nursery;
        private readonly Label status;
        private int shownCount = -1;

        public OrderCardView(Order order, Nursery nursery, System.Action<Order> sell, System.Action<Order> bin)
        {
            Order = order;
            this.nursery = nursery;

            Element = new VisualElement { name = $"order-{order.Id}" };
            Element.AddToClassList(CardClass);

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("species-icon");
            if (order.Species is SpeciesDefinition species && species.Icon != null)
                icon.style.backgroundImage = new StyleBackground(species.Icon);
            Element.Add(icon);

            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("order-card__body");
            var title = new Label($"{order.Species.DisplayName} ×{order.Quantity}") { name = "title" };
            title.AddToClassList("order-card__title");
            body.Add(title);

            var details = new VisualElement();
            details.AddToClassList("order-card__row");
            var stars = new VisualElement { name = "stars" };
            stars.AddToClassList("stars");
            stars.AddToClassList("stars--small");
            for (var i = 0; i < 3; i++)
            {
                var star = new GlyphIcon { Glyph = Glyph.Star };
                star.AddToClassList("star");
                stars.Add(star);
            }
            StarRow.Show(stars, order.MinStars);
            details.Add(stars);
            var price = new Label(HudText.Price(order.Price)) { name = "price" };
            price.AddToClassList("order-card__price");
            details.Add(price);
            body.Add(details);

            status = new Label { name = "status" };
            status.AddToClassList("order-card__status");
            body.Add(status);
            Element.Add(body);

            // A padlock beside the label while the order can't be filled yet; the status line gives the reason.
            SellButton = new Button(() => sell(Order)) { name = "sell", focusable = false };
            SellButton.AddToClassList("order-card__sell");
            var sellLock = new GlyphIcon { Glyph = Glyph.Lock, pickingMode = PickingMode.Ignore };
            sellLock.AddToClassList("order-card__sell-lock");
            SellButton.Add(sellLock);
            var sellLabel = new Label("Sell") { pickingMode = PickingMode.Ignore };
            sellLabel.AddToClassList("order-card__sell-label");
            SellButton.Add(sellLabel);
            Element.Add(SellButton);

            BinButton = new Button(() => bin(Order)) { name = "bin", focusable = false, tooltip = "Bin this order" };
            BinButton.AddToClassList("order-card__bin");
            BinButton.Add(new GlyphIcon { Glyph = Glyph.Close, pickingMode = PickingMode.Ignore });
            Element.Add(BinButton);

            Refresh();
        }

        public Order Order { get; }
        public VisualElement Element { get; }
        public Button SellButton { get; }
        public Button BinButton { get; }
        public bool IsReady { get; private set; }
        public string StatusText => status.text;

        public void Refresh()
        {
            var count = nursery.CountPlantsFor(Order);
            if (count == shownCount)
                return;

            shownCount = count;
            IsReady = count >= Order.Quantity;
            status.text = IsReady ? "Ready" : $"{Order.Quantity - count} more needed";
            Element.EnableInClassList(ReadyClass, IsReady);
            SellButton.SetEnabled(IsReady);
        }
    }
}
