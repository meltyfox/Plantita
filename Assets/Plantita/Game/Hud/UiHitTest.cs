using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>Converts between Input System screen positions and UI Toolkit panel positions, and asks whether a point is on UI.</summary>
    public static class UiHitTest
    {
        /// <summary>
        /// True if a screen position (Input System coordinates, origin bottom-left) lands on pickable UI.
        /// Layout containers in the HUD are set to picking-mode Ignore, so only real panels and buttons count.
        /// </summary>
        public static bool IsOverUi(UIDocument document, Vector2 screenPosition)
        {
            var panel = document != null && document.isActiveAndEnabled ? document.rootVisualElement?.panel : null;
            if (panel == null)
                return false;

            return panel.Pick(ScreenToPanel(panel, screenPosition)) != null;
        }

        /// <summary>Input System screen position (origin bottom-left) to panel position (origin top-left, panel units).</summary>
        public static Vector2 ScreenToPanel(IPanel panel, Vector2 screenPosition) =>
            RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));

        /// <summary>The inverse of ScreenToPanel, for tests that need to tap a given element.</summary>
        public static Vector2 PanelToScreen(IPanel panel, Vector2 panelPosition)
        {
            // ScreenToPanel is a scale plus offset, so two sample points recover it without depending on how PanelSettings scales.
            var origin = RuntimePanelUtils.ScreenToPanel(panel, Vector2.zero);
            var unit = RuntimePanelUtils.ScreenToPanel(panel, Vector2.one) - origin;
            var flipped = new Vector2((panelPosition.x - origin.x) / unit.x, (panelPosition.y - origin.y) / unit.y);
            return new Vector2(flipped.x, Screen.height - flipped.y);
        }
    }
}
