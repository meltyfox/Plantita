using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.PlantStatus
{
    /// <summary>
    /// Outlines sampled to polygons so a shape can be filled up to a level. Painter2D can't clip a fill, so the
    /// "filled from the bottom" icons cut their polygon at the level and fill what's left.
    /// </summary>
    internal static class PolygonShapes
    {
        public static void AddCubic(List<Vector2> points, Vector2 p0, Vector2 c1, Vector2 c2, Vector2 p3, int steps = 12)
        {
            for (var i = points.Count == 0 ? 0 : 1; i <= steps; i++)
            {
                var t = (float)i / steps;
                var u = 1 - t;
                points.Add(u * u * u * p0 + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * p3);
            }
        }

        /// <summary>The part of a polygon at or below panel height y (panel y grows downwards).</summary>
        public static List<Vector2> ClipBelow(IReadOnlyList<Vector2> polygon, float y)
        {
            var clipped = new List<Vector2>();
            for (var i = 0; i < polygon.Count; i++)
            {
                var a = polygon[i];
                var b = polygon[(i + 1) % polygon.Count];
                var aIn = a.y >= y;
                var bIn = b.y >= y;
                if (aIn)
                    clipped.Add(a);
                if (aIn != bIn)
                    clipped.Add(Vector2.Lerp(a, b, (y - a.y) / (b.y - a.y)));
            }
            return clipped;
        }

        public static void Path(Painter2D painter, IReadOnlyList<Vector2> polygon)
        {
            painter.BeginPath();
            painter.MoveTo(polygon[0]);
            for (var i = 1; i < polygon.Count; i++)
                painter.LineTo(polygon[i]);
            painter.ClosePath();
        }

        /// <summary>Fills the polygon from its lowest point up to fraction of its height, then outlines all of it.</summary>
        public static void FillFromBottom(Painter2D painter, IReadOnlyList<Vector2> polygon, float fraction, Color fill, Color outline, float lineWidth)
        {
            float top = float.MaxValue, bottom = float.MinValue;
            foreach (var point in polygon)
            {
                top = Mathf.Min(top, point.y);
                bottom = Mathf.Max(bottom, point.y);
            }

            if (fraction > 0)
            {
                var level = Mathf.Lerp(bottom, top, Mathf.Clamp01(fraction));
                var filled = ClipBelow(polygon, level);
                if (filled.Count >= 3)
                {
                    painter.fillColor = fill;
                    Path(painter, filled);
                    painter.Fill();
                }
            }

            painter.strokeColor = outline;
            painter.lineWidth = lineWidth;
            painter.lineJoin = LineJoin.Round;
            Path(painter, polygon);
            painter.Stroke();
        }
    }
}
