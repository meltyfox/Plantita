using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.PlantStatus
{
    /// <summary>
    /// A temperature bar over a fixed 10 to 30 °C scale with no labels. One gradient spans the whole track, cold to
    /// hot, and is revealed up to the current temperature rather than squeezed into the filled part, so a colour always
    /// means the same temperature. Two ticks mark the plant's ideal range.
    /// </summary>
    [UxmlElement]
    public partial class TemperatureTrack : VisualElement
    {
        public const float ScaleMin = 10;
        public const float ScaleMax = 30;

        // Enough bands that neighbouring colours are indistinguishable at HUD sizes.
        private const int GradientSlices = 48;

        private float temperature = ScaleMin;
        private float idealMin = ScaleMin;
        private float idealMax = ScaleMax;
        private Color coldColor = Color.grey;
        private Color hotColor = Color.red;
        private Color trackColor = new Color(0, 0, 0, 0.12f);
        private Color tickColor = Color.black;

        public TemperatureTrack()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public float Temperature
        {
            get => temperature;
            set { if (!Mathf.Approximately(temperature, value)) { temperature = value; MarkDirtyRepaint(); } }
        }

        public float IdealMin
        {
            get => idealMin;
            set { if (!Mathf.Approximately(idealMin, value)) { idealMin = value; MarkDirtyRepaint(); } }
        }

        public float IdealMax
        {
            get => idealMax;
            set { if (!Mathf.Approximately(idealMax, value)) { idealMax = value; MarkDirtyRepaint(); } }
        }

        public Color ColdColor
        {
            get => coldColor;
            set { if (coldColor != value) { coldColor = value; MarkDirtyRepaint(); } }
        }

        public Color HotColor
        {
            get => hotColor;
            set { if (hotColor != value) { hotColor = value; MarkDirtyRepaint(); } }
        }

        public Color TickColor
        {
            get => tickColor;
            set { if (tickColor != value) { tickColor = value; MarkDirtyRepaint(); } }
        }

        /// <summary>0 to 1 along the track for a temperature, clamped to the scale.</summary>
        public static float TrackFraction(float celsius) => Mathf.InverseLerp(ScaleMin, ScaleMax, celsius);

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            if (rect.width <= 0 || rect.height <= 0)
                return;

            var painter = context.painter2D;
            var trackTop = rect.yMin + rect.height * 0.25f;
            var trackBottom = rect.yMax - rect.height * 0.25f;

            // A thermometer: a bulb as tall as the element on the left, the scale running from its centre along the tube.
            var bulbRadius = rect.height * 0.5f;
            var bulbCentre = new Vector2(rect.xMin + bulbRadius, rect.center.y);
            var scaleLeft = bulbCentre.x;
            var scaleWidth = rect.xMax - scaleLeft;
            var filledTo = scaleLeft + TrackFraction(temperature) * scaleWidth;

            painter.fillColor = trackColor;
            Rectangle(painter, scaleLeft, trackTop, rect.xMax, trackBottom);

            var sliceWidth = scaleWidth / GradientSlices;
            for (var i = 0; i < GradientSlices; i++)
            {
                var left = scaleLeft + i * sliceWidth;
                if (left >= filledTo)
                    break;

                // Each slice keeps the colour of its place on the track; only its right edge is cut at the reading.
                painter.fillColor = Color.Lerp(coldColor, hotColor, (i + 0.5f) / GradientSlices);
                Rectangle(painter, left, trackTop, Mathf.Min(left + sliceWidth + 0.5f, filledTo), trackBottom);
            }

            // The bulb always holds liquid, in the colour of the bottom of the scale.
            painter.fillColor = coldColor;
            painter.BeginPath();
            painter.Arc(bulbCentre, bulbRadius, 0, 360);
            painter.Fill();

            painter.fillColor = tickColor;
            foreach (var ideal in new[] { idealMin, idealMax })
            {
                var x = scaleLeft + TrackFraction(ideal) * scaleWidth;
                Rectangle(painter, x - 1, rect.yMin, x + 1, rect.yMax);
            }
        }

        private static void Rectangle(Painter2D painter, float left, float top, float right, float bottom)
        {
            painter.BeginPath();
            painter.MoveTo(new Vector2(left, top));
            painter.LineTo(new Vector2(right, top));
            painter.LineTo(new Vector2(right, bottom));
            painter.LineTo(new Vector2(left, bottom));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
