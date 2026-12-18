using System;
using Plantita.Game.Greenhouse;
using Plantita.Sim.Greenhouse;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Drag
{
    /// <summary>
    /// Dragging anything from the HUD onto a bench slot. A copy of its icon follows the pointer and the slot under it
    /// is outlined eucalyptus where letting go would work and terracotta where it wouldn't. Letting go over a slot that
    /// takes it does it; anywhere else cancels.
    /// </summary>
    public sealed class TrayDrag
    {
        private const string HiddenClass = "hidden";

        // Press and hold this long before a drag starts, so a quick tap stays a tap and a swipe can still scroll a list.
        private const long HoldMilliseconds = 180;

        // Moving further than this (panel units) before the hold completes means the player is scrolling, not dragging.
        private const float ScrollSlop = 12;

        private readonly SlotInteraction interaction;
        private readonly UiPalette palette;
        private readonly GlyphIcon ghost;
        private BenchSlotView outlined;
        private string ghostColorClass;

        public TrayDrag(SlotInteraction interaction, UiPalette palette, GlyphIcon ghost)
        {
            this.interaction = interaction;
            this.palette = palette;
            this.ghost = ghost;
            ghost.pickingMode = PickingMode.Ignore;
        }

        public ITrayDrop Payload { get; private set; }
        public bool IsDragging => Payload != null;

        /// <summary>The slot currently outlined under the drag, or null.</summary>
        public BenchSlotView Outlined => outlined;

        public event Action<ITrayDrop> Started;

        /// <summary>Raised when a drag ends: the slot it was dropped on (null if cancelled) and what happened.</summary>
        public event Action<ITrayDrop, BenchSlotView, SlotActionResult?> Ended;

        /// <summary>Starts dragging. Positions are in panel space, as UI pointer events give them.</summary>
        public void Begin(ITrayDrop payload, Vector2 panelPosition)
        {
            if (payload == null)
                return;
            if (IsDragging)
                Cancel();

            Payload = payload;
            ghost.Glyph = payload.Glyph;
            if (ghostColorClass != null)
                ghost.RemoveFromClassList(ghostColorClass);
            ghostColorClass = payload.ColorClass;
            if (ghostColorClass != null)
                ghost.AddToClassList(ghostColorClass);
            ghost.RemoveFromClassList(HiddenClass);
            Started?.Invoke(payload);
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
                target.ShowDropOutline(Payload.CanDropOn(target.Slot) ? palette.EucalyptusGreen : palette.Terracotta);
        }

        /// <summary>Lets go. Returns what happened, or null when nothing was there to take it and the drag was cancelled.</summary>
        public SlotActionResult? Drop(Vector2 panelPosition)
        {
            if (!IsDragging)
                return null;

            var payload = Payload;
            var target = SlotUnder(panelPosition);
            SlotActionResult? result = target != null && payload.CanDropOn(target.Slot) ? payload.DropOn(target.Slot) : null;
            End();
            Ended?.Invoke(payload, result.HasValue ? target : null, result);
            return result;
        }

        public void Cancel()
        {
            if (!IsDragging)
                return;

            var payload = Payload;
            End();
            Ended?.Invoke(payload, null, null);
        }

        /// <summary>
        /// Makes an element a drag source: press and hold it to drag what payloadFor returns. A null payload means it
        /// can't be dragged right now, and the press is left alone.
        /// </summary>
        public void RegisterSource(VisualElement source, Func<ITrayDrop> payloadFor)
        {
            var pendingPointer = -1;
            var pressedAt = Vector2.zero;
            IVisualElementScheduledItem hold = null;

            void ForgetPress()
            {
                pendingPointer = -1;
                hold?.Pause();
            }

            source.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (IsDragging || payloadFor() == null)
                    return;

                pendingPointer = evt.pointerId;
                pressedAt = evt.position;
                hold?.Pause();
                hold = source.schedule.Execute(() =>
                {
                    if (pendingPointer < 0)
                        return;

                    var payload = payloadFor();
                    var pointer = pendingPointer;
                    pendingPointer = -1;
                    if (payload == null)
                        return;

                    source.CapturePointer(pointer);
                    Begin(payload, pressedAt);
                }).StartingIn(HoldMilliseconds);
            });
            source.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (evt.pointerId == pendingPointer && Vector2.Distance(evt.position, pressedAt) > ScrollSlop)
                    ForgetPress();
                else if (IsDragging && source.HasPointerCapture(evt.pointerId))
                    MoveTo(evt.position);
            });
            source.RegisterCallback<PointerLeaveEvent>(evt =>
            {
                if (evt.pointerId == pendingPointer)
                    ForgetPress();
            });
            source.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (evt.pointerId == pendingPointer)
                {
                    ForgetPress();
                    return;
                }
                if (!source.HasPointerCapture(evt.pointerId))
                    return;

                source.ReleasePointer(evt.pointerId);
                Drop(evt.position);
                evt.StopPropagation();
            });
            source.RegisterCallback<PointerCaptureOutEvent>(_ => Cancel());
        }

        private BenchSlotView SlotUnder(Vector2 panelPosition)
        {
            var panel = ghost.panel;
            return panel == null ? null : interaction.SlotAt(UiHitTest.PanelToScreen(panel, panelPosition));
        }

        private void End()
        {
            ClearOutline();
            Payload = null;
            ghost.AddToClassList(HiddenClass);
        }

        private void ClearOutline()
        {
            if (outlined != null)
                outlined.HideDropOutline();
            outlined = null;
        }
    }
}
