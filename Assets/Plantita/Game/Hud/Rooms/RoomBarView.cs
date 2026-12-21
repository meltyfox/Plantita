using Plantita.Game.Rooms;
using Plantita.Sim;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Rooms
{
    /// <summary>
    /// The row of room buttons along the bottom of the screen: Glasshouse, Stock room and Shop. Each pans the camera to
    /// centre its room. A room's button appears once the room is in use (the stock room has shelves, the shop is bought),
    /// and the whole row stays hidden while the glasshouse is the only place to go or while a drawer is open over it.
    /// </summary>
    public sealed class RoomBarView
    {
        private const string HiddenClass = "hidden";
        private const string SelectedClass = "room-button--selected";

        private readonly VisualElement bar;
        private readonly RoomNavigator navigator;
        private readonly Nursery nursery;

        public RoomBarView(VisualElement bar, RoomNavigator navigator, Nursery nursery)
        {
            this.bar = bar;
            this.navigator = navigator;
            this.nursery = nursery;
            GlasshouseButton = bar.Q<Button>("room-glasshouse");
            StockRoomButton = bar.Q<Button>("room-stock-room");
            ShopButton = bar.Q<Button>("room-shop");
            GlasshouseButton.clicked += () => navigator.GoTo(NurseryView.Glasshouse);
            StockRoomButton.clicked += () => navigator.GoTo(NurseryView.StockRoom);
            ShopButton.clicked += () => navigator.GoTo(NurseryView.PlantShop);
            Refresh(false);
        }

        public VisualElement Element => bar;
        public Button GlasshouseButton { get; }
        public Button StockRoomButton { get; }
        public Button ShopButton { get; }

        public bool IsShown => !bar.ClassListContains(HiddenClass);

        public bool IsAvailable(NurseryView view) => view switch
        {
            NurseryView.StockRoom => navigator.Has(view) && nursery.StockRoom.Capacity > 0,
            NurseryView.PlantShop => navigator.Has(view) && nursery.Shop.IsOwned(),
            _ => navigator.Has(view),
        };

        /// <param name="covered">Whether a drawer is open over the bottom of the screen.</param>
        public void Refresh(bool covered)
        {
            var stockRoom = IsAvailable(NurseryView.StockRoom);
            var shop = IsAvailable(NurseryView.PlantShop);
            bar.EnableInClassList(HiddenClass, covered || !(stockRoom || shop));
            StockRoomButton.EnableInClassList(HiddenClass, !stockRoom);
            ShopButton.EnableInClassList(HiddenClass, !shop);
            GlasshouseButton.EnableInClassList(SelectedClass, navigator.Current == NurseryView.Glasshouse);
            StockRoomButton.EnableInClassList(SelectedClass, navigator.Current == NurseryView.StockRoom);
            ShopButton.EnableInClassList(SelectedClass, navigator.Current == NurseryView.PlantShop);
        }
    }
}
