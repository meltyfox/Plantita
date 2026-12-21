using System;
using Plantita.Game.Hud;
using Plantita.Game.Sales;
using Plantita.Sim.Greenhouse;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Reports a click or tap on the greenhouse as a tap on the bench slot under it (or on no slot), so the HUD can show
    /// that slot's status or close what's open. Everything done to a slot is dragged there from the HUD instead.
    /// Bound to Pointer controls, which the Input System implements for mouse, pen and touchscreen alike,
    /// so there is no separate touch code path.
    /// </summary>
    public sealed class SlotInteraction : MonoBehaviour
    {
        private const float MaxRayDistance = 100;

        [SerializeField] private GreenhouseView greenhouse;
        [SerializeField] private Camera viewCamera;

        [Tooltip("UI on these documents swallows taps, so pressing a button doesn't also tend the slot behind it.")]
        [SerializeField] private UIDocument[] blockingUi;

        [Tooltip("Only colliders on these layers count as bench slots.")]
        [SerializeField] private LayerMask slotLayers = ~0;

        [Tooltip("Button: pressing on a slot taps it.")]
        [SerializeField] private InputActionReference tendAction;

        [Tooltip("Value (Vector2): screen position used for hover.")]
        [SerializeField] private InputActionReference pointAction;

        public BenchSlotView HoveredSlot { get; private set; }
        public Camera ViewCamera => viewCamera;
        public GreenhouseView Greenhouse => greenhouse;
        /// <summary>Raised for every tap on the greenhouse, with the slot it hit or null.</summary>
        public event Action<BenchSlotView> SlotTapped;

        /// <summary>Raised when a tap lands on the order board outside the glasshouse.</summary>
        public event Action OrderBoardTapped;

        /// <summary>Raised when the stock room or the plant shop is tapped.</summary>
        public event Action<Rooms.RoomKind> RoomTapped;

        private void OnEnable()
        {
            tendAction.action.performed += OnTendPerformed;

            // Project-wide actions are normally enabled already; enabling here as well keeps this working when the
            // input system has been reset, as the input test fixture does. Not disabled in OnDisable because the
            // actions are shared with anything else that reads the Player map.
            tendAction.action.Enable();
            pointAction.action.Enable();
        }

        private void OnDisable() => tendAction.action.performed -= OnTendPerformed;

        private void Update()
        {
            // Over a panel the hovered slot stays put, so moving onto the HUD doesn't count as hovering whatever is behind it.
            var position = pointAction.action.ReadValue<Vector2>();
            if (!IsOverBlockingUi(position))
                HoveredSlot = SlotAt(position);
        }

        /// <summary>
        /// Taps the greenhouse at a screen position. Public so tests and other UI can drive the same path as a press.
        /// Returns false when the position is over the HUD, which handles its own taps.
        /// </summary>
        public bool TryTapAt(Vector2 screenPosition)
        {
            if (IsOverBlockingUi(screenPosition))
                return false;

            var hit = ColliderAt(screenPosition);
            if (hit != null && hit.GetComponentInParent<OrderBoardProp>() != null)
            {
                SlotTapped?.Invoke(null);
                OrderBoardTapped?.Invoke();
                return true;
            }

            var room = hit != null ? hit.GetComponentInParent<Rooms.RoomView>() : null;
            if (room != null)
            {
                SlotTapped?.Invoke(null);
                RoomTapped?.Invoke(room.Kind);
                return true;
            }

            var slotView = hit != null ? hit.GetComponentInParent<BenchSlotView>() : null;
            SlotTapped?.Invoke(slotView);
            return slotView != null;
        }

        private void OnTendPerformed(InputAction.CallbackContext context)
        {
            // Read the position from the device that pressed. On a touchscreen the Point action may still
            // hold the previous touch's position in the same frame as a new touch begins.
            var position = context.control.device is Pointer pointer
                ? pointer.position.ReadValue()
                : pointAction.action.ReadValue<Vector2>();

            TryTapAt(position);
        }

        public bool IsOverBlockingUi(Vector2 screenPosition)
        {
            if (blockingUi == null)
                return false;

            foreach (var document in blockingUi)
                if (UiHitTest.IsOverUi(document, screenPosition))
                    return true;

            return false;
        }

        /// <summary>The bench slot under a screen position, or null.</summary>
        public BenchSlotView SlotAt(Vector2 screenPosition)
        {
            var hit = ColliderAt(screenPosition);
            return hit != null ? hit.GetComponentInParent<BenchSlotView>() : null;
        }

        private Collider ColliderAt(Vector2 screenPosition)
        {
            if (viewCamera == null)
                return null;

            var ray = viewCamera.ScreenPointToRay(screenPosition);
            return Physics.Raycast(ray, out var hit, MaxRayDistance, slotLayers, QueryTriggerInteraction.Ignore)
                ? hit.collider
                : null;
        }
    }
}
