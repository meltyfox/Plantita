using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.PlantStatus
{
    /// <summary>
    /// Four lozenges for shade, dim, indirect and bright light. The current light fills them from the left; a heart
    /// sits above the band the plant needs; the fill colour says too little, just right or too much.
    /// </summary>
    [UxmlElement]
    public partial class LightLozenges : VisualElement
    {
        private int filled;
        private int preferred;
        private Color fillColor = Color.green;
        private Color emptyColor = new Color(0, 0, 0, 0.12f);
        private Color heartColor = Color.green;

        public LightLozenges()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>0 to 4 lozenges filled.</summary>
        public int Filled
        {
            get => filled;
            set { if (filled != value) { filled = value; MarkDirtyRepaint(); } }
        }

        /// <summary>0 to 3: the band with the heart above it.</summary>
        public int Preferred
        {
            get => preferred;
            set { if (preferred != value) { preferred = value; MarkDirtyRepaint(); } }
        }

        public Color FillColor
        {
            get => fillColor;
            set { if (fillColor != value) { fillColor = value; MarkDirtyRepaint(); } }
        }

        public Color EmptyColor
        {
            get => emptyColor;
            set { if (emptyColor != value) { emptyColor = value; MarkDirtyRepaint(); } }
        }

        public Color HeartColor
        {
            get => heartColor;
            set { if (heartColor != value) { heartColor = value; MarkDirtyRepaint(); } }
        }

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            if (rect.width <= 0 || rect.height <= 0)
                return;

            var painter = context.painter2D;
            var slot = rect.width / LightBands.Count;
            var gap = slot * 0.14f;
            var lozengeTop = rect.yMin + rect.height * 0.55f;
            for (var i = 0; i < LightBands.Count; i++)
            {
                var left = rect.xMin + i * slot + gap / 2;
                painter.fillColor = i < filled ? fillColor : emptyColor;
                GlyphIcon.RoundedBar(painter, new Vector2(left, lozengeTop), new Vector2(left + slot - gap, rect.yMax));
            }

            // A solid heart, the same shape as the heart glyph, centred over the preferred lozenge.
            var heartSize = Mathf.Min(slot * 0.7f, rect.height * 0.5f);
            var heartOrigin = new Vector2(rect.xMin + (preferred + 0.5f) * slot - heartSize / 2, rect.yMin);
            Vector2 P(float x, float y) => heartOrigin + new Vector2(x, y) * heartSize;
            painter.fillColor = heartColor;
            painter.BeginPath();
            painter.MoveTo(P(0.5f, 0.9f));
            painter.BezierCurveTo(P(0.1f, 0.62f), P(0.02f, 0.38f), P(0.12f, 0.24f));
            painter.BezierCurveTo(P(0.24f, 0.08f), P(0.44f, 0.1f), P(0.5f, 0.28f));
            painter.BezierCurveTo(P(0.56f, 0.1f), P(0.76f, 0.08f), P(0.88f, 0.24f));
            painter.BezierCurveTo(P(0.98f, 0.38f), P(0.9f, 0.62f), P(0.5f, 0.9f));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
