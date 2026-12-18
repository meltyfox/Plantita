using System.Collections.Generic;
using Plantita.Sim;
using Plantita.Sim.Sales;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Orders
{
    /// <summary>
    /// One channel's orders in the Sell drawer, as cards that come and go with the board. Shows "new orders on Monday"
    /// while the page is empty.
    /// </summary>
    public sealed class OrderBoardView
    {
        private readonly SalesChannel channel;
        private readonly Nursery nursery;
        private readonly VisualElement list;
        private readonly VisualElement empty;
        private readonly System.Action<Order> sell;
        private readonly Dictionary<Order, OrderCardView> cards = new Dictionary<Order, OrderCardView>();

        public OrderBoardView(VisualElement page, SalesChannel channel, Nursery nursery, System.Action<Order> sell)
        {
            this.channel = channel;
            this.nursery = nursery;
            this.sell = sell;
            list = page.Q(className: "order-list");
            empty = page.Q(className: "drawer__empty");

            foreach (var order in nursery.Orders.OrdersFrom(channel))
                Add(order);
            nursery.Orders.OrderPosted += Add;
            nursery.Orders.OrderRemoved += Remove;
            RefreshEmptyState();
        }

        public IEnumerable<OrderCardView> Cards => cards.Values;

        /// <summary>Whether any order here could be filled now.</summary>
        public bool AnyReady
        {
            get
            {
                foreach (var card in cards.Values)
                    if (card.IsReady)
                        return true;
                return false;
            }
        }

        public void Refresh()
        {
            foreach (var card in cards.Values)
                card.Refresh();
        }

        public void Unsubscribe()
        {
            nursery.Orders.OrderPosted -= Add;
            nursery.Orders.OrderRemoved -= Remove;
        }

        private void Add(Order order)
        {
            if (order.Channel != channel || cards.ContainsKey(order))
                return;

            var card = new OrderCardView(order, nursery, sell, o => nursery.Orders.Bin(o));
            cards.Add(order, card);
            list.Add(card.Element);
            RefreshEmptyState();
        }

        private void Remove(Order order)
        {
            if (!cards.Remove(order, out var card))
                return;
            card.Element.RemoveFromHierarchy();
            RefreshEmptyState();
        }

        private void RefreshEmptyState() => empty.EnableInClassList("hidden", cards.Count > 0);
    }
}
