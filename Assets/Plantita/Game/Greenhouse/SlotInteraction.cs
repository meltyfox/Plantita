using System;
using Plantita.Game.Hud;
using Plantita.Sim.Greenhouse;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Turns a click or tap into a Tend on the bench slot under the pointer, and tracks which slot is hovered.
    /// Bound to Pointer controls, which the Input System implements for mouse, pen and touchscreen alike,
    /// so there is no separate touch code path.
    /// </summary>
    public sealed class SlotInteraction : MonoBehaviour
    {
        private const float MaxRayDistance = 100;

        [SerializeField] private GreenhouseView greenhouse;
        [SerializeField] private StockPicker stockPicker;
        [SerializeField] private Camera viewCamera;

        [Tooltip("UI on these documents swallows taps, so pressing a button doesn't also tend the slot behind it.")]
        [SerializeField] private UIDocument[] blockingUi;

        [Tooltip("Only colliders on these layers count as bench slots.")]
        [SerializeField] private LayerMask slotLayers = ~0;

        [Tooltip("Button: pressing on a slot tends it.")]
        [SerializeField] private InputActionReference tendAction;

        [Tooltip("Value (Vector2): screen position used for hover.")]
        [SerializeField] private InputActionReference pointAction;

        public BenchSlotView HoveredSlot { get; private set; }
        public Camera ViewCamera => viewCamera;
        public GreenhouseView Greenhouse => greenhouse;
        public SlotActionResult? LastResult { get; private set; }

        /// <summary>Raised after every tend attempt that hit a slot, successful or not.</summary>
        public event Action<BenchSlotView, SlotActionResult> Tended;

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
            // Over a panel the hovered slot stays put, so the pointer can travel from a slot to the inspector's
            // buttons without the inspector switching to whatever slot is behind the panel.
            var position = pointAction.action.ReadValue<Vector2>();
            if (!IsOverBlockingUi(position))
                HoveredSlot = FindSlotAt(position);
        }

        /// <summary>Tends the slot at a screen position. Public so tests and other UI can drive the same path as a tap.</summary>
        public bool TryTendAt(Vector2 screenPosition)
        {
            if (IsOverBlockingUi(screenPosition))
                return false;

            var slotView = FindSlotAt(screenPosition);
            if (slotView == null)
                return false;

            var result = greenhouse.Nursery.Tend(slotView.Slot.Coord, stockPicker != null ? stockPicker.Choice : StockChoice.None);
            HoveredSlot = slotView;
            LastResult = result;
            Tended?.Invoke(slotView, result);
            return true;
        }

        private void OnTendPerformed(InputAction.CallbackContext context)
        {
            // Read the position from the device that pressed. On a touchscreen the Point action may still
            // hold the previous touch's position in the same frame as a new touch begins.
            var position = context.control.device is Pointer pointer
                ? pointer.position.ReadValue()
                : pointAction.action.ReadValue<Vector2>();

            TryTendAt(position);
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

        private BenchSlotView FindSlotAt(Vector2 screenPosition)
        {
            if (viewCamera == null)
                return null;

            var ray = viewCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out var hit, MaxRayDistance, slotLayers, QueryTriggerInteraction.Ignore))
                return null;

            return hit.collider.GetComponentInParent<BenchSlotView>();
        }
    }
}
