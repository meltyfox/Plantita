using System;
using Plantita.Sim;
using Plantita.Sim.Plants;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Rooms
{
    /// <summary>
    /// The Sell drawer's Stock room page: how full the room is, and a card per tray with how long it stays prime and a
    /// button that puts it on the shop's shelves. Orders take plants from here as well as from the benches.
    /// </summary>
    public sealed class StockRoomView
    {
        private readonly Nursery nursery;
        private readonly Label header;
        private readonly Label empty;

        public StockRoomView(VisualElement page, Nursery nursery, Action<Tray> moveToShop)
        {
            this.nursery = nursery;
            header = page.Q<Label>("stock-room-header");
            empty = page.Q<Label>("stock-room-empty");
            empty.text = HudText.StockRoomEmpty;
            Trays = new RoomTrayList(page.Q("stock-room-list"), HudText.ToShopButton, moveToShop, HudText.PrimeLine);
            Refresh();
        }

        public RoomTrayList Trays { get; }
        public string HeaderText => header.text;

        public void Refresh()
        {
            var room = nursery.StockRoom;
            header.text = HudText.StockRoomHeader(room.Trays.Count, room.Capacity);
            Trays.Show(room.Trays, nursery.Shop.IsTrading && nursery.Shop.Shelves.HasRoom);
            empty.EnableInClassList("hidden", room.Trays.Count > 0);
        }
    }
}
