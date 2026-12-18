using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>Lights the first N of a row of star glyphs.</summary>
    public static class StarRow
    {
        public const string LitClass = "star--lit";

        public static void Show(VisualElement row, int stars)
        {
            var index = 0;
            foreach (var star in row.Children())
                star.EnableInClassList(LitClass, index++ < stars);
        }
    }
}
