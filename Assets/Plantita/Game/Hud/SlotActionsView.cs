using Plantita.Sim.Greenhouse;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// The plant status popup's action icons for the slot it shows: water, pot on and cuttings, each dragged onto a tray
    /// (see ActionDragController). Icons that can't apply are hidden, and cuttings are greyed out until some are ready.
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
        }

        public VisualElement Element { get; }
        public VisualElement Water { get; }
        public VisualElement PotOn { get; }
        public VisualElement Cuttings { get; }

        /// <summary>True for an icon that is shown and not greyed out, so dragging it can do something.</summary>
        public static bool IsUsable(VisualElement icon) =>
            !icon.ClassListContains(HiddenClass) && !icon.ClassListContains(DisabledClass);

        /// <summary>Called every frame with the slot the popup shows, or null.</summary>
        public void Show(BenchSlot slot)
        {
            if (slot == null || slot.IsEmpty)
                return;

            var tray = slot.Tray;
            var mother = slot.Mother;
            SetVisible(Water, mother != null || (tray != null && tray.IsGrowing));
            SetVisible(PotOn, tray != null && tray.IsReadyToPotOn);
            SetVisible(Cuttings, mother != null);
            Cuttings.EnableInClassList(DisabledClass, mother == null || !mother.HasCuttingsReady);
        }

        private static void SetVisible(VisualElement element, bool visible) => element.EnableInClassList(HiddenClass, !visible);
    }
}
