using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.PlantStatus
{
    /// <summary>A droplet outline that fills from the bottom with the water a plant has left before it gets thirsty.</summary>
    [UxmlElement]
    public partial class WaterDropIcon : VisualElement
    {
        private float fill;
        private Color fillColor = Color.blue;
        private Color outlineColor = Color.blue;

        public WaterDropIcon()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>0 (thirsty) to 1 (just watered).</summary>
        public float Fill
        {
            get => fill;
            set { if (!Mathf.Approximately(fill, value)) { fill = value; MarkDirtyRepaint(); } }
        }

        public Color FillColor
        {
            get => fillColor;
            set { if (fillColor != value) { fillColor = value; MarkDirtyRepaint(); } }
        }

        public Color OutlineColor
        {
            get => outlineColor;
            set { if (outlineColor != value) { outlineColor = value; MarkDirtyRepaint(); } }
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = Mathf.Min(contentRect.width, contentRect.height);
            if (size <= 0)
                return;

            var origin = contentRect.center - Vector2.one * size / 2;
            Vector2 P(float x, float y) => origin + new Vector2(x, y) * size;

            var drop = new List<Vector2>();
            PolygonShapes.AddCubic(drop, P(0.5f, 0.06f), P(0.62f, 0.3f), P(0.82f, 0.46f), P(0.82f, 0.64f));
            PolygonShapes.AddCubic(drop, P(0.82f, 0.64f), P(0.82f, 0.84f), P(0.66f, 0.95f), P(0.5f, 0.95f));
            PolygonShapes.AddCubic(drop, P(0.5f, 0.95f), P(0.34f, 0.95f), P(0.18f, 0.84f), P(0.18f, 0.64f));
            PolygonShapes.AddCubic(drop, P(0.18f, 0.64f), P(0.18f, 0.46f), P(0.38f, 0.3f), P(0.5f, 0.06f));
            drop.RemoveAt(drop.Count - 1);
            PolygonShapes.FillFromBottom(context.painter2D, drop, fill, fillColor, outlineColor, size * 0.06f);
        }
    }
}
