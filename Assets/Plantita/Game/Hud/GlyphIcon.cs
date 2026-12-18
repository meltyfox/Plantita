using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    public enum Glyph
    {
        None,
        Coin,
        Heart,
        Star,
        Drop,
        Sun,
        Leaf,
        Pause,
        Play,
        Fast,
        Lock,
        Bag,
        Clock,
        Close,
        Snowflake,
        Flame,
        Pot,
        Scissors,
        Pound,
        Blossom,
        FallingLeaf,
        Thermometer,
        WateringCan,
    }

    /// <summary>
    /// A small vector icon drawn with UI Toolkit's Painter2D, tinted by the USS --glyph-color property.
    /// Vector rather than textures so icons stay crisp at every panel scale, from a 4K monitor to a phone,
    /// without an atlas to maintain, and rather than font symbols because the default font has no stars or hearts.
    /// </summary>
    [UxmlElement]
    public partial class GlyphIcon : VisualElement
    {
        private static readonly CustomStyleProperty<Color> GlyphColorProperty = new CustomStyleProperty<Color>("--glyph-color");

        private Glyph glyph;
        private Color color = Color.white;

        public GlyphIcon()
        {
            AddToClassList("glyph");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
        }

        [UxmlAttribute]
        public Glyph Glyph
        {
            get => glyph;
            set
            {
                if (glyph == value)
                    return;
                glyph = value;
                MarkDirtyRepaint();
            }
        }

        private void OnCustomStyleResolved(CustomStyleResolvedEvent evt)
        {
            if (evt.customStyle.TryGetValue(GlyphColorProperty, out var resolved) && resolved != color)
            {
                color = resolved;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = Mathf.Min(contentRect.width, contentRect.height);
            if (size <= 0 || glyph == Glyph.None)
                return;

            // Shapes are authored on a 0..1 square, centred in the content rect.
            var origin = contentRect.center - Vector2.one * size / 2;
            var painter = context.painter2D;
            painter.fillColor = color;
            painter.strokeColor = color;
            painter.lineJoin = LineJoin.Round;
            painter.lineCap = LineCap.Round;

            Vector2 P(float x, float y) => origin + new Vector2(x, y) * size;

            switch (glyph)
            {
                case Glyph.Coin:
                    Circle(painter, P(0.5f, 0.5f), size * 0.44f);
                    painter.Fill();
                    painter.fillColor = new Color(1, 1, 1, 0.45f);
                    Circle(painter, P(0.5f, 0.5f), size * 0.26f);
                    painter.Fill();
                    break;

                case Glyph.Heart:
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.9f));
                    painter.BezierCurveTo(P(0.1f, 0.62f), P(0.02f, 0.38f), P(0.12f, 0.24f));
                    painter.BezierCurveTo(P(0.24f, 0.08f), P(0.44f, 0.1f), P(0.5f, 0.28f));
                    painter.BezierCurveTo(P(0.56f, 0.1f), P(0.76f, 0.08f), P(0.88f, 0.24f));
                    painter.BezierCurveTo(P(0.98f, 0.38f), P(0.9f, 0.62f), P(0.5f, 0.9f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.Star:
                    painter.BeginPath();
                    for (var i = 0; i < 10; i++)
                    {
                        var radius = i % 2 == 0 ? 0.48f : 0.21f;
                        var angle = Mathf.Deg2Rad * (-90 + i * 36);
                        var point = P(0.5f + Mathf.Cos(angle) * radius, 0.53f + Mathf.Sin(angle) * radius);
                        if (i == 0)
                            painter.MoveTo(point);
                        else
                            painter.LineTo(point);
                    }
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.Drop:
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.06f));
                    painter.BezierCurveTo(P(0.62f, 0.3f), P(0.82f, 0.46f), P(0.82f, 0.64f));
                    painter.BezierCurveTo(P(0.82f, 0.84f), P(0.66f, 0.95f), P(0.5f, 0.95f));
                    painter.BezierCurveTo(P(0.34f, 0.95f), P(0.18f, 0.84f), P(0.18f, 0.64f));
                    painter.BezierCurveTo(P(0.18f, 0.46f), P(0.38f, 0.3f), P(0.5f, 0.06f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.Sun:
                    Circle(painter, P(0.5f, 0.5f), size * 0.2f);
                    painter.Fill();
                    painter.lineWidth = size * 0.09f;
                    for (var i = 0; i < 8; i++)
                    {
                        var angle = Mathf.Deg2Rad * (i * 45);
                        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        painter.BeginPath();
                        painter.MoveTo(P(0.5f, 0.5f) + direction * size * 0.32f);
                        painter.LineTo(P(0.5f, 0.5f) + direction * size * 0.44f);
                        painter.Stroke();
                    }
                    break;

                case Glyph.Leaf:
                    painter.BeginPath();
                    painter.MoveTo(P(0.14f, 0.86f));
                    painter.BezierCurveTo(P(0.1f, 0.4f), P(0.4f, 0.12f), P(0.88f, 0.12f));
                    painter.BezierCurveTo(P(0.9f, 0.6f), P(0.6f, 0.9f), P(0.14f, 0.86f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.Pause:
                    RoundedBar(painter, P(0.24f, 0.18f), P(0.42f, 0.82f));
                    RoundedBar(painter, P(0.58f, 0.18f), P(0.76f, 0.82f));
                    break;

                case Glyph.Play:
                    Triangle(painter, P(0.28f, 0.16f), P(0.84f, 0.5f), P(0.28f, 0.84f));
                    break;

                case Glyph.Fast:
                    Triangle(painter, P(0.1f, 0.2f), P(0.5f, 0.5f), P(0.1f, 0.8f));
                    Triangle(painter, P(0.5f, 0.2f), P(0.9f, 0.5f), P(0.5f, 0.8f));
                    break;

                case Glyph.Lock:
                    painter.lineWidth = size * 0.1f;
                    painter.BeginPath();
                    painter.Arc(P(0.5f, 0.42f), size * 0.2f, Angle.Degrees(180), Angle.Degrees(360));
                    painter.Stroke();
                    RoundedBar(painter, P(0.2f, 0.42f), P(0.8f, 0.9f));
                    break;

                case Glyph.Bag:
                    painter.lineWidth = size * 0.08f;
                    painter.BeginPath();
                    painter.Arc(P(0.5f, 0.36f), size * 0.16f, Angle.Degrees(180), Angle.Degrees(360));
                    painter.Stroke();
                    painter.BeginPath();
                    painter.MoveTo(P(0.18f, 0.34f));
                    painter.LineTo(P(0.82f, 0.34f));
                    painter.LineTo(P(0.88f, 0.9f));
                    painter.LineTo(P(0.12f, 0.9f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.Clock:
                    painter.lineWidth = size * 0.1f;
                    Circle(painter, P(0.5f, 0.5f), size * 0.38f);
                    painter.Stroke();
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.26f));
                    painter.LineTo(P(0.5f, 0.5f));
                    painter.LineTo(P(0.66f, 0.6f));
                    painter.Stroke();
                    break;

                case Glyph.Close:
                    painter.lineWidth = size * 0.13f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.24f, 0.24f));
                    painter.LineTo(P(0.76f, 0.76f));
                    painter.MoveTo(P(0.76f, 0.24f));
                    painter.LineTo(P(0.24f, 0.76f));
                    painter.Stroke();
                    break;

                case Glyph.Snowflake:
                    painter.lineWidth = size * 0.09f;
                    for (var i = 0; i < 3; i++)
                    {
                        var angle = Mathf.Deg2Rad * (90 + i * 60);
                        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size * 0.42f;
                        painter.BeginPath();
                        painter.MoveTo(P(0.5f, 0.5f) - direction);
                        painter.LineTo(P(0.5f, 0.5f) + direction);
                        painter.Stroke();
                    }
                    break;

                case Glyph.Flame:
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.05f));
                    painter.BezierCurveTo(P(0.6f, 0.3f), P(0.84f, 0.42f), P(0.82f, 0.66f));
                    painter.BezierCurveTo(P(0.8f, 0.86f), P(0.66f, 0.95f), P(0.5f, 0.95f));
                    painter.BezierCurveTo(P(0.3f, 0.95f), P(0.16f, 0.84f), P(0.18f, 0.64f));
                    painter.BezierCurveTo(P(0.2f, 0.48f), P(0.32f, 0.42f), P(0.34f, 0.28f));
                    painter.BezierCurveTo(P(0.42f, 0.36f), P(0.44f, 0.44f), P(0.42f, 0.52f));
                    painter.BezierCurveTo(P(0.56f, 0.4f), P(0.56f, 0.22f), P(0.5f, 0.05f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.Pot:
                    RoundedBar(painter, P(0.14f, 0.32f), P(0.86f, 0.46f));
                    painter.BeginPath();
                    painter.MoveTo(P(0.2f, 0.46f));
                    painter.LineTo(P(0.8f, 0.46f));
                    painter.LineTo(P(0.7f, 0.9f));
                    painter.LineTo(P(0.3f, 0.9f));
                    painter.ClosePath();
                    painter.Fill();
                    painter.lineWidth = size * 0.07f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.3f));
                    painter.BezierCurveTo(P(0.5f, 0.2f), P(0.6f, 0.1f), P(0.74f, 0.1f));
                    painter.Stroke();
                    break;

                case Glyph.Scissors:
                    painter.lineWidth = size * 0.08f;
                    Circle(painter, P(0.28f, 0.74f), size * 0.13f);
                    painter.Stroke();
                    Circle(painter, P(0.72f, 0.74f), size * 0.13f);
                    painter.Stroke();
                    painter.BeginPath();
                    painter.MoveTo(P(0.36f, 0.63f));
                    painter.LineTo(P(0.76f, 0.1f));
                    painter.MoveTo(P(0.64f, 0.63f));
                    painter.LineTo(P(0.24f, 0.1f));
                    painter.Stroke();
                    break;

                case Glyph.Pound:
                    painter.lineWidth = size * 0.11f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.7f, 0.26f));
                    painter.BezierCurveTo(P(0.66f, 0.12f), P(0.38f, 0.1f), P(0.38f, 0.32f));
                    painter.LineTo(P(0.38f, 0.66f));
                    painter.BezierCurveTo(P(0.38f, 0.76f), P(0.32f, 0.84f), P(0.24f, 0.86f));
                    painter.LineTo(P(0.76f, 0.86f));
                    painter.MoveTo(P(0.24f, 0.52f));
                    painter.LineTo(P(0.6f, 0.52f));
                    painter.Stroke();
                    break;

                case Glyph.Blossom:
                    for (var i = 0; i < 5; i++)
                    {
                        var angle = Mathf.Deg2Rad * (-90 + i * 72);
                        Circle(painter, P(0.5f, 0.5f) + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size * 0.24f, size * 0.17f);
                        painter.Fill();
                    }
                    painter.fillColor = new Color(1, 1, 1, 0.6f);
                    Circle(painter, P(0.5f, 0.5f), size * 0.1f);
                    painter.Fill();
                    break;

                case Glyph.FallingLeaf:
                    painter.BeginPath();
                    painter.MoveTo(P(0.18f, 0.6f));
                    painter.BezierCurveTo(P(0.24f, 0.26f), P(0.56f, 0.1f), P(0.86f, 0.18f));
                    painter.BezierCurveTo(P(0.84f, 0.52f), P(0.56f, 0.74f), P(0.18f, 0.6f));
                    painter.ClosePath();
                    painter.Fill();
                    painter.lineWidth = size * 0.07f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.3f, 0.52f));
                    painter.LineTo(P(0.12f, 0.88f));
                    painter.Stroke();
                    break;

                case Glyph.Thermometer:
                    painter.lineWidth = size * 0.08f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.4f, 0.62f));
                    painter.LineTo(P(0.4f, 0.18f));
                    painter.Arc(P(0.5f, 0.18f), size * 0.1f, Angle.Degrees(180), Angle.Degrees(360));
                    painter.LineTo(P(0.6f, 0.62f));
                    painter.Stroke();
                    Circle(painter, P(0.5f, 0.76f), size * 0.16f);
                    painter.Fill();
                    RoundedBar(painter, P(0.46f, 0.36f), P(0.54f, 0.7f));
                    break;

                case Glyph.WateringCan:
                    RoundedBar(painter, P(0.22f, 0.4f), P(0.66f, 0.86f));
                    painter.lineWidth = size * 0.08f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.3f, 0.42f));
                    painter.BezierCurveTo(P(0.3f, 0.2f), P(0.58f, 0.2f), P(0.58f, 0.42f));
                    painter.Stroke();
                    painter.lineWidth = size * 0.09f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.64f, 0.66f));
                    painter.LineTo(P(0.86f, 0.36f));
                    painter.Stroke();
                    Circle(painter, P(0.88f, 0.33f), size * 0.07f);
                    painter.Fill();
                    break;
            }
        }

        internal static void Circle(Painter2D painter, Vector2 centre, float radius)
        {
            painter.BeginPath();
            painter.Arc(centre, radius, Angle.Degrees(0), Angle.Degrees(360));
            painter.ClosePath();
        }

        private static void Triangle(Painter2D painter, Vector2 a, Vector2 b, Vector2 c)
        {
            painter.BeginPath();
            painter.MoveTo(a);
            painter.LineTo(b);
            painter.LineTo(c);
            painter.ClosePath();
            painter.Fill();
        }

        internal static void RoundedBar(Painter2D painter, Vector2 topLeft, Vector2 bottomRight)
        {
            var radius = Mathf.Min(bottomRight.x - topLeft.x, bottomRight.y - topLeft.y) * 0.25f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(topLeft.x + radius, topLeft.y));
            painter.ArcTo(new Vector2(bottomRight.x, topLeft.y), bottomRight, radius);
            painter.ArcTo(bottomRight, new Vector2(topLeft.x, bottomRight.y), radius);
            painter.ArcTo(new Vector2(topLeft.x, bottomRight.y), topLeft, radius);
            painter.ArcTo(topLeft, new Vector2(bottomRight.x, topLeft.y), radius);
            painter.ClosePath();
            painter.Fill();
        }
    }
}
