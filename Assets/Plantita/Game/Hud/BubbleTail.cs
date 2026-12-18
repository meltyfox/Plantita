using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>A small downward triangle under an alert bubble, pointing at the tray the alert is about.</summary>
    [UxmlElement]
    public partial class BubbleTail : VisualElement
    {
        public BubbleTail()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("bubble__tail");
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            if (rect.width <= 0 || rect.height <= 0)
                return;

            // The tail takes the ring's colour, set by USS as the element's border colour so one rule styles both.
            var painter = context.painter2D;
            painter.fillColor = resolvedStyle.borderTopColor;
            painter.BeginPath();
            painter.MoveTo(new Vector2(rect.xMin, rect.yMin));
            painter.LineTo(new Vector2(rect.xMax, rect.yMin));
            painter.LineTo(new Vector2(rect.center.x, rect.yMax));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
