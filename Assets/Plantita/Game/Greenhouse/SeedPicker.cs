using Plantita.Game.Plants;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Which seed an empty-plot tap plants. Drawn with IMGUI because it is throwaway:
    /// the UI Toolkit HUD replaces the buttons in M3, and only the Selected property needs to survive.
    /// </summary>
    public sealed class SeedPicker : MonoBehaviour
    {
        // IMGUI is laid out for this screen height and scaled to the real one, so buttons stay tappable on phones.
        private const float ReferenceHeight = 720;
        private const float ButtonWidth = 130;
        private const float ButtonHeight = 44;
        private const float Margin = 12;

        [SerializeField] private SpeciesDefinition[] seeds;
        [SerializeField] private int selectedIndex;

        public SpeciesDefinition Selected =>
            seeds != null && selectedIndex >= 0 && selectedIndex < seeds.Length ? seeds[selectedIndex] : null;

        public void Select(int index) => selectedIndex = Mathf.Clamp(index, 0, seeds.Length - 1);

        /// <summary>
        /// True if a screen point (Input System coordinates, origin bottom-left) is over the picker,
        /// so a tap on a button doesn't also plant into the bed behind it.
        /// </summary>
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            if (seeds == null)
                return false;

            var guiPoint = new Vector2(screenPoint.x, Screen.height - screenPoint.y) / GuiScale;
            return PanelRect.Contains(guiPoint);
        }

        private static float GuiScale => Screen.height / ReferenceHeight;

        private Rect PanelRect
        {
            get
            {
                var height = seeds.Length * (ButtonHeight + 4) + 24;
                var scaledScreenHeight = Screen.height / GuiScale;
                return new Rect(Margin, scaledScreenHeight - height - Margin, ButtonWidth + 16, height);
            }
        }

        private void OnGUI()
        {
            if (seeds == null || seeds.Length == 0)
                return;

            GUI.matrix = Matrix4x4.Scale(Vector3.one * GuiScale);
            var panel = PanelRect;
            GUI.Box(panel, "Seed");

            for (var i = 0; i < seeds.Length; i++)
            {
                var rect = new Rect(panel.x + 8, panel.y + 20 + i * (ButtonHeight + 4), ButtonWidth, ButtonHeight);
                var label = i == selectedIndex ? $"> {seeds[i].DisplayName}" : seeds[i].DisplayName;
                if (GUI.Button(rect, label))
                    selectedIndex = i;
            }
        }
    }
}
