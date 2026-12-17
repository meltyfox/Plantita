using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.PlantStatus
{
    /// <summary>
    /// A tray's age: a leaf that fills from the bottom as it grows, under four dots in a semicircle, one per growth stage
    /// (rooting, young plants, finished, overgrown) read left to right. Leaf and dots take the current stage's colour.
    /// </summary>
    [UxmlElement]
    public partial class AgeLeafIcon : VisualElement
    {
        public const int StageCount = 4;

        private float fill;
        private int stagesReached;
        private Color stageColor = Color.green;

        public AgeLeafIcon()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>0 to 1: how much of the leaf is filled.</summary>
        public float Fill
        {
            get => fill;
            set { if (!Mathf.Approximately(fill, value)) { fill = value; MarkDirtyRepaint(); } }
        }

        /// <summary>0 to 4: how many stage dots are filled.</summary>
        public int StagesReached
        {
            get => stagesReached;
            set { if (stagesReached != value) { stagesReached = value; MarkDirtyRepaint(); } }
        }

        public Color StageColor
        {
            get => stageColor;
            set { if (stageColor != value) { stageColor = value; MarkDirtyRepaint(); } }
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = Mathf.Min(contentRect.width, contentRect.height);
            if (size <= 0)
                return;

            var origin = contentRect.center - Vector2.one * size / 2;
            Vector2 P(float x, float y) => origin + new Vector2(x, y) * size;
            var painter = context.painter2D;

            // A pointed leaf on a short stalk: both ends taper, so it reads as a leaf rather than a droplet.
            var tip = P(0.5f, 0.4f);
            var base_ = P(0.5f, 0.88f);
            var leaf = new List<Vector2>();
            PolygonShapes.AddCubic(leaf, base_, P(0.76f, 0.8f), P(0.78f, 0.56f), tip);
            PolygonShapes.AddCubic(leaf, tip, P(0.22f, 0.56f), P(0.24f, 0.8f), base_);
            leaf.RemoveAt(leaf.Count - 1);
            PolygonShapes.FillFromBottom(painter, leaf, fill, stageColor, stageColor, size * 0.05f);

            painter.strokeColor = stageColor;
            painter.lineWidth = size * 0.05f;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.MoveTo(base_);
            painter.LineTo(P(0.5f, 0.97f));
            painter.Stroke();

            // Even semicircle above the tip, clockwise from the left: 157.5°, 112.5°, 67.5°, 22.5°.
            for (var i = 0; i < StageCount; i++)
            {
                var angle = Mathf.Deg2Rad * (180 - (i + 0.5f) * 180f / StageCount);
                var centre = tip + new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle)) * size * 0.3f;
                GlyphIcon.Circle(painter, centre, size * 0.06f);
                if (i < stagesReached)
                {
                    painter.fillColor = stageColor;
                    painter.Fill();
                }
                else
                {
                    painter.strokeColor = stageColor;
                    painter.lineWidth = size * 0.03f;
                    painter.Stroke();
                }
            }
        }
    }
}
