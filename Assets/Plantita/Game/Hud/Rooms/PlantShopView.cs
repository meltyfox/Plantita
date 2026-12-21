using System;
using Plantita.Sim;
using Plantita.Sim.Plants;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Rooms
{
    /// <summary>
    /// The Sell drawer's My shop page. Locked until the shop is bought; then it shows footfall and this week's sales,
    /// the shelves with each tray's price and a button back to the stock room, and Mothball or Reopen.
    /// </summary>
    public sealed class PlantShopView
    {
        private const string HiddenClass = "hidden";

        private readonly Nursery nursery;
        private readonly VisualElement locked;
        private readonly Label lockedText;
        private readonly VisualElement open;
        private readonly Label status;
        private readonly Label week;
        private readonly Label shelvesHeader;
        private readonly Label empty;
        private readonly Func<string> lockedReason;

        public PlantShopView(VisualElement page, Nursery nursery, Action<Tray> moveToStock, Func<string> lockedReason)
        {
            this.nursery = nursery;
            this.lockedReason = lockedReason;
            locked = page.Q("shop-locked");
            lockedText = page.Q<Label>("shop-locked-text");
            open = page.Q("shop-open");
            status = page.Q<Label>("shop-status");
            week = page.Q<Label>("shop-week");
            shelvesHeader = page.Q<Label>("shop-shelves-header");
            empty = page.Q<Label>("shop-empty");
            empty.text = HudText.ShopEmpty;
            Shelves = new RoomTrayList(page.Q("shop-list"), HudText.ToStockButton, moveToStock,
                tray => HudText.Each(nursery.Shop.PriceFor(tray)));
            MothballButton = page.Q<Button>("shop-mothball");
            MothballButton.clicked += ToggleMothball;
            Refresh();
        }

        public RoomTrayList Shelves { get; }
        public Button MothballButton { get; }
        public bool IsLocked => !locked.ClassListContains(HiddenClass);
        public string StatusText => status.text;

        public void Refresh()
        {
            var shop = nursery.Shop;
            var owned = shop.IsOwned();
            locked.EnableInClassList(HiddenClass, owned);
            open.EnableInClassList(HiddenClass, !owned);
            if (!owned)
            {
                lockedText.text = lockedReason();
                return;
            }

            status.text = shop.IsMothballed ? HudText.ShopMothballed : HudText.ShopFootfall(shop.ExpectedCustomersToday);
            week.text = HudText.ShopWeek(shop.SoldThisWeek, shop.MissedThisWeek);
            shelvesHeader.text = HudText.ShopShelves(shop.Shelves.Trays.Count, shop.Shelves.Capacity);
            Shelves.Show(shop.Shelves.Trays, nursery.StockRoom.HasRoom);
            empty.EnableInClassList(HiddenClass, shop.Shelves.Trays.Count > 0);
            MothballButton.text = shop.IsMothballed ? HudText.ShopReopen : HudText.ShopMothball;
        }

        private void ToggleMothball()
        {
            if (nursery.Shop.IsMothballed)
                nursery.Shop.Reopen();
            else
                nursery.Shop.Mothball();
            Refresh();
        }
    }
}
