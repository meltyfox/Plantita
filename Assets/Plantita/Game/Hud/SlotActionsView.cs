using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// The plant status popup's action icons for the slot it shows: water, pot on and cuttings, each dragged onto a tray
    /// (see ActionDragController), and for a ready tray, To stock and To shop, which move it with a tap. Icons that can't
    /// apply are hidden; cuttings are greyed out until some are ready, and the moves while their room is full or shut.
    /// </summary>
    public sealed class SlotActionsView
    {
        private const string HiddenClass = "hidden";
        private const string DisabledClass = "action-icon--disabled";

        public SlotActionsView(VisualElement root)
        {
            Element = root;
            Water = root.Q("action-water");
            PotOn = root.Q("action-pot-on");
            Cuttings = root.Q("action-cuttings");
            ToStock = root.Q<Button>("action-to-stock");
            ToStock.tooltip = HudText.ToStockTooltip;
            ToShop = root.Q<Button>("action-to-shop");
            ToShop.tooltip = HudText.ToShopTooltip;
        }

        public VisualElement Element { get; }
        public VisualElement Water { get; }
        public VisualElement PotOn { get; }
        public VisualElement Cuttings { get; }
        public Button ToStock { get; }
        public Button ToShop { get; }

        /// <summary>True for an icon that is shown and not greyed out, so dragging it can do something.</summary>
        public static bool IsUsable(VisualElement icon) =>
            !icon.ClassListContains(HiddenClass) && !icon.ClassListContains(DisabledClass);

        /// <summary>Called every frame with the slot the popup shows, or null.</summary>
        public void Show(BenchSlot slot, Nursery nursery)
        {
            if (slot == null || slot.IsEmpty)
                return;

            var tray = slot.Tray;
            var mother = slot.Mother;
            SetVisible(Water, mother != null || (tray != null && tray.IsGrowing));
            SetVisible(PotOn, tray != null && tray.IsReadyToPotOn);
            SetVisible(Cuttings, mother != null);
            Cuttings.EnableInClassList(DisabledClass, mother == null || !mother.HasCuttingsReady);

            var ready = tray != null && tray.IsReadyToSell;
            SetVisible(ToStock, ready);
            ToStock.EnableInClassList(DisabledClass, !nursery.StockRoom.HasRoom);
            SetVisible(ToShop, ready && nursery.Shop.IsOwned());
            ToShop.EnableInClassList(DisabledClass, !nursery.Shop.IsTrading || !nursery.Shop.Shelves.HasRoom);
        }

        private static void SetVisible(VisualElement element, bool visible) => element.EnableInClassList(HiddenClass, !visible);
    }
}
