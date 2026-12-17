using System;
using Plantita.Game.Greenhouse;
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
    /// Press and hold an action icon in the plant status popup, drag it over the greenhouse and let go on a tray to do it.
    /// The popup steps aside, a copy of the icon follows the pointer, and the tray base under it is outlined green where
    /// the action would work and terracotta where it wouldn't. Letting go anywhere else cancels.
    /// </summary>
    public sealed class ActionDragController
    {
        private const string HiddenClass = "hidden";

        private readonly PlantStatusView popup;
        private readonly SlotInteraction interaction;
        private readonly UiPalette palette;
        private readonly GlyphIcon ghost;
        private readonly Action<SlotActionResult> onResult;

        private BenchSlotView source;
        private BenchSlotView outlined;

        public ActionDragController(PlantStatusView popup, SlotActionsView actions, SlotInteraction interaction,
            UiPalette palette, GlyphIcon ghost, Action<SlotActionResult> onResult)
        {
            this.popup = popup;
            this.interaction = interaction;
            this.palette = palette;
            this.ghost = ghost;
            this.onResult = onResult;
            ghost.pickingMode = PickingMode.Ignore;

            RegisterDrag(actions.Water, TrayAction.Water);
            RegisterDrag(actions.PotOn, TrayAction.PotOn);
            RegisterDrag(actions.Cuttings, TrayAction.TakeCuttings);
        }

        public bool IsDragging => source != null;
        public TrayAction Dragged { get; private set; }

        /// <summary>The slot currently outlined under the drag, or null.</summary>
        public BenchSlotView Outlined => outlined;

        /// <summary>Starts dragging an action from the popup's slot. Positions are in panel space, as UI pointer events give them.</summary>
        public void Begin(TrayAction action, Vector2 panelPosition)
        {
            if (popup.Slot == null)
                return;

            source = popup.Slot;
            Dragged = action;
            popup.HideForDrag();
            ghost.Glyph = GlyphFor(action);
            foreach (TrayAction each in System.Enum.GetValues(typeof(TrayAction)))
                ghost.EnableInClassList(ColorClassFor(each), each == action);
            ghost.RemoveFromClassList(HiddenClass);
            MoveTo(panelPosition);
        }

        public void MoveTo(Vector2 panelPosition)
        {
            if (!IsDragging)
                return;

            ghost.style.left = panelPosition.x;
            ghost.style.top = panelPosition.y;

            var target = SlotUnder(panelPosition);
            if (target != outlined)
                ClearOutline();
            outlined = target;
            if (target != null)
                target.ShowDropOutline(CanDrop(Dragged, source.Slot, target.Slot) ? palette.EucalyptusGreen : palette.Terracotta);
        }

        /// <summary>Lets go: does the action if the slot under the pointer takes it, otherwise cancels. Returns the result.</summary>
        public SlotActionResult Drop(Vector2 panelPosition)
        {
            if (!IsDragging)
                return SlotActionResult.NotAvailable;

            var target = SlotUnder(panelPosition);
            var result = target != null && CanDrop(Dragged, source.Slot, target.Slot)
                ? Perform(Dragged, source.Slot, target.Slot)
                : SlotActionResult.NotAvailable;

            var reopenOn = result == SlotActionResult.NotAvailable || target.Slot.IsEmpty ? source : target;
            End();
            popup.ReopenAfterDrag(reopenOn);
            if (result != SlotActionResult.NotAvailable)
                onResult(result);
            return result;
        }

        public void Cancel()
        {
            if (!IsDragging)
                return;

            var reopenOn = source;
            End();
            popup.ReopenAfterDrag(reopenOn);
        }

        /// <summary>Whether letting go of an action over a slot would do it: the outline's green or terracotta.</summary>
        public static bool CanDrop(TrayAction action, BenchSlot source, BenchSlot target) => action switch
        {
            TrayAction.Water => !target.IsEmpty,
            TrayAction.PotOn => target.Tray != null && target.Tray.IsReadyToPotOn,
            TrayAction.TakeCuttings => target.IsEmpty && source.Mother != null && source.Mother.HasCuttingsReady,
            _ => false,
        };

        public static Glyph GlyphFor(TrayAction action) => action switch
        {
            TrayAction.Water => Glyph.WateringCan,
            TrayAction.PotOn => Glyph.Pot,
            _ => Glyph.Scissors,
        };

        // The same colour classes as the popup's icons, so the dragged copy looks like the icon that was picked up.
        private static string ColorClassFor(TrayAction action) => action switch
        {
            TrayAction.Water => "glyph--water",
            TrayAction.PotOn => "glyph--pot",
            _ => "glyph--leaf",
        };

        private SlotActionResult Perform(TrayAction action, BenchSlot source, BenchSlot target)
        {
            var glasshouse = interaction.Greenhouse.Glasshouse;
            return action switch
            {
                TrayAction.Water => glasshouse.TryWater(target.Coord),
                TrayAction.PotOn => glasshouse.TryPotOn(target.Coord),
                _ => glasshouse.TryTakeCuttings(source.Coord, target.Coord),
            };
        }

        private BenchSlotView SlotUnder(Vector2 panelPosition)
        {
            var panel = ghost.panel;
            return panel == null ? null : interaction.SlotAt(UiHitTest.PanelToScreen(panel, panelPosition));
        }

        private void End()
        {
            ClearOutline();
            source = null;
            ghost.AddToClassList(HiddenClass);
        }

        private void ClearOutline()
        {
            if (outlined != null)
                outlined.HideDropOutline();
            outlined = null;
        }

        private void RegisterDrag(VisualElement icon, TrayAction action)
        {
            icon.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (!SlotActionsView.IsUsable(icon))
                    return;

                icon.CapturePointer(evt.pointerId);
                Begin(action, evt.position);
                evt.StopPropagation();
            });
            icon.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (icon.HasPointerCapture(evt.pointerId))
                    MoveTo(evt.position);
            });
            icon.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!icon.HasPointerCapture(evt.pointerId))
                    return;

                icon.ReleasePointer(evt.pointerId);
                Drop(evt.position);
                evt.StopPropagation();
            });
            icon.RegisterCallback<PointerCaptureOutEvent>(_ => Cancel());
        }
    }
}
