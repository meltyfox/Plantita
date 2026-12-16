using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// Switches the HUD between landscape and portrait layouts and keeps it inside the device's safe area.
    /// The layouts themselves live in USS under the .portrait and .landscape classes; this only picks one.
    /// </summary>
    public static class ResponsiveLayout
    {
        public const string PortraitClass = "portrait";
        public const string LandscapeClass = "landscape";

        public static bool IsPortrait(Vector2 panelSize) => panelSize.y > panelSize.x;

        public static void ApplyOrientation(VisualElement root, Vector2 panelSize)
        {
            var portrait = IsPortrait(panelSize);
            root.EnableInClassList(PortraitClass, portrait);
            root.EnableInClassList(LandscapeClass, !portrait);
        }

        /// <summary>
        /// Padding, in panel units, that keeps content out of notches and rounded corners.
        /// Screen.safeArea uses a bottom-left origin in pixels; the panel is top-left in its own scaled units.
        /// </summary>
        public static RectOffsetFloat SafeAreaPadding(Rect safeArea, Vector2 screenSize, Vector2 panelSize)
        {
            if (screenSize.x <= 0 || screenSize.y <= 0)
                return default;

            var scaleX = panelSize.x / screenSize.x;
            var scaleY = panelSize.y / screenSize.y;
            return new RectOffsetFloat(
                left: Mathf.Max(0, safeArea.xMin) * scaleX,
                right: Mathf.Max(0, screenSize.x - safeArea.xMax) * scaleX,
                top: Mathf.Max(0, screenSize.y - safeArea.yMax) * scaleY,
                bottom: Mathf.Max(0, safeArea.yMin) * scaleY);
        }

        public static void ApplyPadding(VisualElement element, RectOffsetFloat padding)
        {
            element.style.paddingLeft = padding.Left;
            element.style.paddingRight = padding.Right;
            element.style.paddingTop = padding.Top;
            element.style.paddingBottom = padding.Bottom;
        }
    }

    public readonly struct RectOffsetFloat
    {
        public RectOffsetFloat(float left, float right, float top, float bottom)
        {
            Left = left;
            Right = right;
            Top = top;
            Bottom = bottom;
        }

        public float Left { get; }
        public float Right { get; }
        public float Top { get; }
        public float Bottom { get; }

        public override string ToString() => $"(L {Left}, R {Right}, T {Top}, B {Bottom})";
    }
}
