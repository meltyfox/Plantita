using System;
using Plantita.Game.Greenhouse;
using Plantita.Game.Hud.Drag;
using Plantita.Sim.Greenhouse;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.PlantStatus
{
    public enum TrayAction
    {
        Water,
        PotOn,
        TakeCuttings,
    }

    /// <summary>
    /// The plant status popup's action icons as drag sources: hold one, drag it onto a tray and let go to do it.
    /// The popup steps aside during the drag and springs back beside the slot the action ended on.
    /// </summary>
    public sealed class ActionDragController
    {
        private readonly PlantStatusView popup;
        private readonly TrayDrag drag;
        private readonly Glasshouse glasshouse;

        public ActionDragController(PlantStatusView popup, SlotActionsView actions, TrayDrag drag, Glasshouse glasshouse,
            Func<SlotCoord, BenchSlotView> viewAt)
        {
            this.popup = popup;
            this.drag = drag;
            this.glasshouse = glasshouse;

            drag.RegisterSource(actions.Water, () => PayloadIfUsable(actions.Water, TrayAction.Water));
            drag.RegisterSource(actions.PotOn, () => PayloadIfUsable(actions.PotOn, TrayAction.PotOn));
            drag.RegisterSource(actions.Cuttings, () => PayloadIfUsable(actions.Cuttings, TrayAction.TakeCuttings));

            drag.Started += payload =>
            {
                if (payload is ActionDrop)
                    popup.HideForDrag();
            };
            drag.Ended += (payload, target, result) =>
            {
                if (payload is not ActionDrop action)
                    return;

                // A drop that did something ends the job, so the popup stays shut until the next tap; a cancelled
                // drag puts it back on its tray to try again.
                if (result.HasValue)
                    popup.Close();
                else
                    popup.ReopenAfterDrag(viewAt(action.Source.Coord));
            };
        }

        /// <summary>Starts dragging an action from the popup's slot, as holding its icon does.</summary>
        public void Begin(TrayAction action, Vector2 panelPosition)
        {
            if (popup.Slot != null)
                drag.Begin(new ActionDrop(action, popup.Slot.Slot, glasshouse), panelPosition);
        }

        public void MoveTo(Vector2 panelPosition) => drag.MoveTo(panelPosition);
        public SlotActionResult? Drop(Vector2 panelPosition) => drag.Drop(panelPosition);
        public void Cancel() => drag.Cancel();
        public BenchSlotView Outlined => drag.Outlined;

        /// <summary>Whether letting go of an action over a slot would do it.</summary>
        public static bool CanDrop(TrayAction action, BenchSlot source, BenchSlot target) => action switch
        {
            TrayAction.Water => !target.IsEmpty,
            TrayAction.PotOn => target.Tray != null && target.Tray.IsReadyToPotOn,
            TrayAction.TakeCuttings => target.IsEmpty && source.Mother != null && source.Mother.HasCuttingsReady,
            _ => false,
        };

        private ITrayDrop PayloadIfUsable(VisualElement icon, TrayAction action) =>
            popup.Slot != null && SlotActionsView.IsUsable(icon) ? new ActionDrop(action, popup.Slot.Slot, glasshouse) : null;

        private sealed class ActionDrop : ITrayDrop
        {
            private readonly TrayAction action;
            private readonly Glasshouse glasshouse;

            public ActionDrop(TrayAction action, BenchSlot source, Glasshouse glasshouse)
            {
                this.action = action;
                this.glasshouse = glasshouse;
                Source = source;
            }

            public BenchSlot Source { get; }

            public Glyph Glyph => action switch
            {
                TrayAction.Water => Glyph.WateringCan,
                TrayAction.PotOn => Glyph.Pot,
                _ => Glyph.Scissors,
            };

            // The same colour classes as the popup's icons, so the dragged copy looks like the icon that was picked up.
            public string ColorClass => action switch
            {
                TrayAction.Water => "glyph--water",
                TrayAction.PotOn => "glyph--pot",
                _ => "glyph--leaf",
            };

            public bool CanDropOn(BenchSlot target) => CanDrop(action, Source, target);

            public SlotActionResult DropOn(BenchSlot target) => action switch
            {
                TrayAction.Water => glasshouse.TryWater(target.Coord),
                TrayAction.PotOn => glasshouse.TryPotOn(target.Coord),
                _ => glasshouse.TryTakeCuttings(Source.Coord, target.Coord),
            };
        }
    }
}
