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
        SeedPacket,
        BuyStock,
        PottedPlant,
        PlantForSale,
        ForkAndTrowel,
        Cart,
        Storefront,
        CashRegister,
        ChevronLeft,
        BenchSpace,
        Bolt,
        Bubbles,
        Curtain,
        Boiler,
        HeatMat,
        Lamp,
        Drip,
        Vent,
        Van,
        Person,
        Tick,
        Rosette,
        Box,
        Tag,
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

                case Glyph.SeedPacket:
                    SeedPacket(painter, P, size, 0.2f, 0.08f, 0.8f, 0.92f);
                    break;

                case Glyph.BuyStock:
                    // A seed packet with a small trowel across its corner.
                    SeedPacket(painter, P, size, 0.12f, 0.06f, 0.66f, 0.82f);
                    Trowel(painter, P, size, P(0.5f, 0.92f), P(0.92f, 0.5f));
                    break;

                case Glyph.PottedPlant:
                    PottedPlant(painter, P, size, 0.5f);
                    break;

                case Glyph.PlantForSale:
                    // A potted plant with a big £ tag hanging from a leaf.
                    PottedPlant(painter, P, size, 0.4f);
                    painter.lineWidth = size * 0.04f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.52f, 0.3f));
                    painter.LineTo(P(0.68f, 0.44f));
                    painter.Stroke();
                    RoundedBar(painter, P(0.6f, 0.42f), P(0.96f, 0.78f));
                    painter.fillColor = new Color(1, 1, 1, 0.9f);
                    painter.strokeColor = new Color(1, 1, 1, 0.9f);
                    painter.lineWidth = size * 0.05f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.86f, 0.5f));
                    painter.BezierCurveTo(P(0.84f, 0.45f), P(0.74f, 0.45f), P(0.74f, 0.53f));
                    painter.LineTo(P(0.74f, 0.66f));
                    painter.BezierCurveTo(P(0.74f, 0.7f), P(0.71f, 0.72f), P(0.69f, 0.72f));
                    painter.LineTo(P(0.88f, 0.72f));
                    painter.MoveTo(P(0.69f, 0.6f));
                    painter.LineTo(P(0.82f, 0.6f));
                    painter.Stroke();
                    break;

                case Glyph.ForkAndTrowel:
                    Trowel(painter, P, size, P(0.2f, 0.9f), P(0.56f, 0.12f));
                    painter.lineWidth = size * 0.07f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.8f, 0.9f));
                    painter.LineTo(P(0.66f, 0.42f));
                    for (var i = -1; i <= 1; i++)
                    {
                        painter.MoveTo(P(0.66f + i * 0.08f, 0.42f));
                        painter.LineTo(P(0.6f + i * 0.08f, 0.1f));
                    }
                    painter.MoveTo(P(0.58f, 0.42f));
                    painter.LineTo(P(0.74f, 0.42f));
                    painter.Stroke();
                    break;

                case Glyph.Cart:
                    painter.lineWidth = size * 0.07f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.06f, 0.18f));
                    painter.LineTo(P(0.2f, 0.18f));
                    painter.LineTo(P(0.3f, 0.66f));
                    painter.LineTo(P(0.8f, 0.66f));
                    painter.Stroke();
                    painter.BeginPath();
                    painter.MoveTo(P(0.24f, 0.28f));
                    painter.LineTo(P(0.9f, 0.28f));
                    painter.LineTo(P(0.82f, 0.56f));
                    painter.LineTo(P(0.3f, 0.56f));
                    painter.ClosePath();
                    painter.Fill();
                    Circle(painter, P(0.36f, 0.82f), size * 0.08f);
                    painter.Fill();
                    Circle(painter, P(0.74f, 0.82f), size * 0.08f);
                    painter.Fill();
                    break;

                case Glyph.Storefront:
                    // Scalloped awning over a shop front with a door.
                    RoundedBar(painter, P(0.1f, 0.14f), P(0.9f, 0.3f));
                    for (var i = 0; i < 4; i++)
                    {
                        Circle(painter, P(0.2f + i * 0.2f, 0.32f), size * 0.1f);
                        painter.Fill();
                    }
                    painter.lineWidth = size * 0.07f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.16f, 0.44f));
                    painter.LineTo(P(0.16f, 0.88f));
                    painter.LineTo(P(0.84f, 0.88f));
                    painter.LineTo(P(0.84f, 0.44f));
                    painter.Stroke();
                    RoundedBar(painter, P(0.42f, 0.58f), P(0.62f, 0.88f));
                    break;

                case Glyph.CashRegister:
                    // A till with a small heart on its display: the player's own shop.
                    RoundedBar(painter, P(0.1f, 0.5f), P(0.9f, 0.9f));
                    RoundedBar(painter, P(0.22f, 0.36f), P(0.78f, 0.52f));
                    RoundedBar(painter, P(0.3f, 0.08f), P(0.7f, 0.36f));
                    painter.fillColor = new Color(1, 1, 1, 0.9f);
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.32f));
                    painter.BezierCurveTo(P(0.38f, 0.24f), P(0.37f, 0.14f), P(0.44f, 0.13f));
                    painter.BezierCurveTo(P(0.48f, 0.12f), P(0.5f, 0.16f), P(0.5f, 0.18f));
                    painter.BezierCurveTo(P(0.5f, 0.16f), P(0.52f, 0.12f), P(0.56f, 0.13f));
                    painter.BezierCurveTo(P(0.63f, 0.14f), P(0.62f, 0.24f), P(0.5f, 0.32f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.BenchSpace:
                    // An empty tray seen from above, with a plus: another slot on the bench.
                    painter.lineWidth = size * 0.08f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.14f, 0.3f));
                    painter.LineTo(P(0.86f, 0.3f));
                    painter.LineTo(P(0.86f, 0.86f));
                    painter.LineTo(P(0.14f, 0.86f));
                    painter.ClosePath();
                    painter.Stroke();
                    painter.lineWidth = size * 0.1f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.42f));
                    painter.LineTo(P(0.5f, 0.74f));
                    painter.MoveTo(P(0.34f, 0.58f));
                    painter.LineTo(P(0.66f, 0.58f));
                    painter.Stroke();
                    break;

                case Glyph.Bolt:
                    painter.BeginPath();
                    painter.MoveTo(P(0.6f, 0.04f));
                    painter.LineTo(P(0.2f, 0.56f));
                    painter.LineTo(P(0.46f, 0.56f));
                    painter.LineTo(P(0.38f, 0.96f));
                    painter.LineTo(P(0.8f, 0.42f));
                    painter.LineTo(P(0.54f, 0.42f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.Bubbles:
                    // Bubble wrap: a pane outline with rows of round cells.
                    painter.lineWidth = size * 0.07f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.1f, 0.1f));
                    painter.LineTo(P(0.9f, 0.1f));
                    painter.LineTo(P(0.9f, 0.9f));
                    painter.LineTo(P(0.1f, 0.9f));
                    painter.ClosePath();
                    painter.Stroke();
                    for (var row = 0; row < 3; row++)
                    for (var column = 0; column < 3; column++)
                    {
                        Circle(painter, P(0.27f + column * 0.23f, 0.27f + row * 0.23f), size * 0.08f);
                        painter.Fill();
                    }
                    break;

                case Glyph.Curtain:
                    // A screen drawn halfway along a rail.
                    RoundedBar(painter, P(0.08f, 0.1f), P(0.92f, 0.18f));
                    painter.BeginPath();
                    painter.MoveTo(P(0.14f, 0.18f));
                    painter.LineTo(P(0.62f, 0.18f));
                    painter.BezierCurveTo(P(0.56f, 0.45f), P(0.66f, 0.7f), P(0.58f, 0.9f));
                    painter.LineTo(P(0.14f, 0.9f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.Boiler:
                    // A boiler cabinet with a flame window.
                    painter.lineWidth = size * 0.08f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.22f, 0.08f));
                    painter.LineTo(P(0.78f, 0.08f));
                    painter.LineTo(P(0.78f, 0.92f));
                    painter.LineTo(P(0.22f, 0.92f));
                    painter.ClosePath();
                    painter.Stroke();
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.4f));
                    painter.BezierCurveTo(P(0.6f, 0.52f), P(0.64f, 0.6f), P(0.62f, 0.68f));
                    painter.BezierCurveTo(P(0.6f, 0.78f), P(0.4f, 0.78f), P(0.38f, 0.68f));
                    painter.BezierCurveTo(P(0.36f, 0.6f), P(0.42f, 0.52f), P(0.5f, 0.4f));
                    painter.ClosePath();
                    painter.Fill();
                    RoundedBar(painter, P(0.32f, 0.18f), P(0.68f, 0.26f));
                    break;

                case Glyph.HeatMat:
                    // A mat with heat rising off it.
                    RoundedBar(painter, P(0.08f, 0.74f), P(0.92f, 0.9f));
                    painter.lineWidth = size * 0.07f;
                    for (var i = 0; i < 3; i++)
                    {
                        var x = 0.28f + i * 0.22f;
                        painter.BeginPath();
                        painter.MoveTo(P(x, 0.64f));
                        painter.BezierCurveTo(P(x - 0.08f, 0.52f), P(x + 0.08f, 0.38f), P(x, 0.22f));
                        painter.Stroke();
                    }
                    break;

                case Glyph.Lamp:
                    // A grow light bar with light falling from it.
                    RoundedBar(painter, P(0.1f, 0.12f), P(0.9f, 0.26f));
                    painter.lineWidth = size * 0.06f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.04f));
                    painter.LineTo(P(0.5f, 0.12f));
                    painter.Stroke();
                    for (var i = 0; i < 4; i++)
                    {
                        var x = 0.2f + i * 0.2f;
                        painter.BeginPath();
                        painter.MoveTo(P(x, 0.38f));
                        painter.LineTo(P(x + (x - 0.5f) * 0.4f, 0.9f));
                        painter.Stroke();
                    }
                    break;

                case Glyph.Drip:
                    // A pipe along the top with drops falling from it.
                    RoundedBar(painter, P(0.06f, 0.14f), P(0.94f, 0.26f));
                    for (var i = 0; i < 3; i++)
                    {
                        var x = 0.22f + i * 0.28f;
                        var y = 0.42f + (i % 2) * 0.2f;
                        painter.BeginPath();
                        painter.MoveTo(P(x, y));
                        painter.BezierCurveTo(P(x + 0.05f, y + 0.08f), P(x + 0.1f, y + 0.14f), P(x + 0.1f, y + 0.2f));
                        painter.BezierCurveTo(P(x + 0.1f, y + 0.27f), P(x - 0.1f, y + 0.27f), P(x - 0.1f, y + 0.2f));
                        painter.BezierCurveTo(P(x - 0.1f, y + 0.14f), P(x - 0.05f, y + 0.08f), P(x, y));
                        painter.ClosePath();
                        painter.Fill();
                    }
                    break;

                case Glyph.Vent:
                    // A roof vent propped open, with air going out.
                    painter.lineWidth = size * 0.08f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.08f, 0.88f));
                    painter.LineTo(P(0.5f, 0.5f));
                    painter.LineTo(P(0.92f, 0.88f));
                    painter.Stroke();
                    painter.BeginPath();
                    painter.MoveTo(P(0.5f, 0.5f));
                    painter.LineTo(P(0.78f, 0.3f));
                    painter.Stroke();
                    painter.lineWidth = size * 0.06f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.36f, 0.4f));
                    painter.BezierCurveTo(P(0.3f, 0.3f), P(0.42f, 0.22f), P(0.36f, 0.1f));
                    painter.MoveTo(P(0.56f, 0.32f));
                    painter.BezierCurveTo(P(0.5f, 0.22f), P(0.62f, 0.16f), P(0.56f, 0.04f));
                    painter.Stroke();
                    break;

                case Glyph.Van:
                    painter.BeginPath();
                    painter.MoveTo(P(0.06f, 0.24f));
                    painter.LineTo(P(0.62f, 0.24f));
                    painter.LineTo(P(0.62f, 0.38f));
                    painter.LineTo(P(0.8f, 0.38f));
                    painter.LineTo(P(0.94f, 0.56f));
                    painter.LineTo(P(0.94f, 0.76f));
                    painter.LineTo(P(0.06f, 0.76f));
                    painter.ClosePath();
                    painter.Fill();
                    painter.fillColor = new Color(1, 1, 1, 0.55f);
                    painter.BeginPath();
                    painter.MoveTo(P(0.68f, 0.44f));
                    painter.LineTo(P(0.78f, 0.44f));
                    painter.LineTo(P(0.86f, 0.56f));
                    painter.LineTo(P(0.68f, 0.56f));
                    painter.ClosePath();
                    painter.Fill();
                    painter.fillColor = color;
                    Circle(painter, P(0.26f, 0.8f), size * 0.11f);
                    painter.Fill();
                    Circle(painter, P(0.76f, 0.8f), size * 0.11f);
                    painter.Fill();
                    break;

                case Glyph.Person:
                    Circle(painter, P(0.5f, 0.26f), size * 0.16f);
                    painter.Fill();
                    painter.BeginPath();
                    painter.MoveTo(P(0.16f, 0.92f));
                    painter.BezierCurveTo(P(0.16f, 0.58f), P(0.32f, 0.48f), P(0.5f, 0.48f));
                    painter.BezierCurveTo(P(0.68f, 0.48f), P(0.84f, 0.58f), P(0.84f, 0.92f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case Glyph.Tick:
                    painter.lineWidth = size * 0.13f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.18f, 0.52f));
                    painter.LineTo(P(0.42f, 0.76f));
                    painter.LineTo(P(0.84f, 0.26f));
                    painter.Stroke();
                    break;

                case Glyph.Rosette:
                    // A prize rosette: a scalloped disc with two ribbon tails.
                    painter.BeginPath();
                    painter.MoveTo(P(0.36f, 0.56f));
                    painter.LineTo(P(0.24f, 0.96f));
                    painter.LineTo(P(0.36f, 0.88f));
                    painter.LineTo(P(0.44f, 0.98f));
                    painter.LineTo(P(0.5f, 0.6f));
                    painter.LineTo(P(0.56f, 0.98f));
                    painter.LineTo(P(0.64f, 0.88f));
                    painter.LineTo(P(0.76f, 0.96f));
                    painter.LineTo(P(0.64f, 0.56f));
                    painter.ClosePath();
                    painter.Fill();
                    painter.BeginPath();
                    for (var i = 0; i < 24; i++)
                    {
                        var radius = i % 2 == 0 ? 0.34f : 0.28f;
                        var angle = Mathf.Deg2Rad * (i * 15);
                        var point = P(0.5f + Mathf.Cos(angle) * radius, 0.38f + Mathf.Sin(angle) * radius);
                        if (i == 0)
                            painter.MoveTo(point);
                        else
                            painter.LineTo(point);
                    }
                    painter.ClosePath();
                    painter.Fill();
                    painter.fillColor = new Color(1, 1, 1, 0.5f);
                    Circle(painter, P(0.5f, 0.38f), size * 0.16f);
                    painter.Fill();
                    painter.fillColor = color;
                    break;

                case Glyph.Box:
                    // A cardboard box with its flaps open: a clear-out.
                    painter.BeginPath();
                    painter.MoveTo(P(0.14f, 0.42f));
                    painter.LineTo(P(0.86f, 0.42f));
                    painter.LineTo(P(0.86f, 0.9f));
                    painter.LineTo(P(0.14f, 0.9f));
                    painter.ClosePath();
                    painter.Fill();
                    Triangle(painter, P(0.14f, 0.38f), P(0.48f, 0.38f), P(0.04f, 0.18f));
                    Triangle(painter, P(0.52f, 0.38f), P(0.86f, 0.38f), P(0.96f, 0.18f));
                    painter.fillColor = new Color(1, 1, 1, 0.5f);
                    painter.BeginPath();
                    painter.MoveTo(P(0.4f, 0.42f));
                    painter.LineTo(P(0.6f, 0.42f));
                    painter.LineTo(P(0.6f, 0.56f));
                    painter.LineTo(P(0.4f, 0.56f));
                    painter.ClosePath();
                    painter.Fill();
                    painter.fillColor = color;
                    break;

                case Glyph.Tag:
                    // A price tag with its string hole: a discount.
                    painter.BeginPath();
                    painter.MoveTo(P(0.08f, 0.5f));
                    painter.LineTo(P(0.36f, 0.16f));
                    painter.LineTo(P(0.92f, 0.16f));
                    painter.LineTo(P(0.92f, 0.84f));
                    painter.LineTo(P(0.36f, 0.84f));
                    painter.ClosePath();
                    painter.Fill();
                    painter.fillColor = new Color(1, 1, 1, 0.6f);
                    Circle(painter, P(0.32f, 0.5f), size * 0.07f);
                    painter.Fill();
                    painter.fillColor = color;
                    break;

                case Glyph.ChevronLeft:
                    painter.lineWidth = size * 0.12f;
                    painter.BeginPath();
                    painter.MoveTo(P(0.62f, 0.2f));
                    painter.LineTo(P(0.36f, 0.5f));
                    painter.LineTo(P(0.62f, 0.8f));
                    painter.Stroke();
                    break;
            }
        }

        private delegate Vector2 Point(float x, float y);

        private static void SeedPacket(Painter2D painter, Point P, float size, float left, float top, float right, float bottom)
        {
            // A packet with a folded top and a leaf printed on its face.
            var color = painter.fillColor;
            RoundedBar(painter, P(left, top + 0.1f), P(right, bottom));
            painter.fillColor = new Color(1, 1, 1, 0.85f);
            var cx = (left + right) / 2;
            var cy = top + 0.1f + (bottom - top - 0.1f) * 0.55f;
            var r = (right - left) * 0.26f;
            painter.BeginPath();
            painter.MoveTo(P(cx - r, cy + r));
            painter.BezierCurveTo(P(cx - r, cy - r * 0.4f), P(cx, cy - r), P(cx + r, cy - r));
            painter.BezierCurveTo(P(cx + r, cy), P(cx + r * 0.3f, cy + r), P(cx - r, cy + r));
            painter.ClosePath();
            painter.Fill();
            painter.fillColor = color;
            painter.lineWidth = size * 0.05f;
            painter.strokeColor = color;
            painter.BeginPath();
            for (var i = 0; i < 4; i++)
            {
                var x = left + (right - left) * (0.12f + i * 0.25f);
                painter.MoveTo(P(x, top + 0.08f));
                painter.LineTo(P(x + (right - left) * 0.12f, top));
            }
            painter.Stroke();
        }

        private static void Trowel(Painter2D painter, Point P, float size, Vector2 handleEnd, Vector2 tip)
        {
            // Handle a third of the way, then a pointed blade to the tip.
            var along = tip - handleEnd;
            var side = new Vector2(-along.y, along.x).normalized * along.magnitude * 0.16f;
            var neck = handleEnd + along * 0.4f;
            painter.lineWidth = size * 0.08f;
            painter.BeginPath();
            painter.MoveTo(handleEnd);
            painter.LineTo(neck);
            painter.Stroke();
            var bladeStart = handleEnd + along * 0.45f;
            painter.BeginPath();
            painter.MoveTo(bladeStart + side);
            painter.BezierCurveTo(bladeStart + side + along * 0.3f, tip + side * 0.4f, tip);
            painter.BezierCurveTo(tip - side * 0.4f, bladeStart - side + along * 0.3f, bladeStart - side);
            painter.ClosePath();
            painter.Fill();
        }

        private static void PottedPlant(Painter2D painter, Point P, float size, float centre)
        {
            // Three leaves over a tapered pot.
            var color = painter.fillColor;
            painter.BeginPath();
            painter.MoveTo(P(centre, 0.52f));
            painter.BezierCurveTo(P(centre - 0.3f, 0.5f), P(centre - 0.34f, 0.22f), P(centre - 0.3f, 0.14f));
            painter.BezierCurveTo(P(centre - 0.12f, 0.2f), P(centre - 0.04f, 0.36f), P(centre, 0.52f));
            painter.ClosePath();
            painter.Fill();
            painter.BeginPath();
            painter.MoveTo(P(centre, 0.52f));
            painter.BezierCurveTo(P(centre + 0.3f, 0.5f), P(centre + 0.34f, 0.22f), P(centre + 0.3f, 0.14f));
            painter.BezierCurveTo(P(centre + 0.12f, 0.2f), P(centre + 0.04f, 0.36f), P(centre, 0.52f));
            painter.ClosePath();
            painter.Fill();
            painter.BeginPath();
            painter.MoveTo(P(centre, 0.5f));
            painter.BezierCurveTo(P(centre - 0.12f, 0.34f), P(centre - 0.08f, 0.12f), P(centre, 0.04f));
            painter.BezierCurveTo(P(centre + 0.08f, 0.12f), P(centre + 0.12f, 0.34f), P(centre, 0.5f));
            painter.ClosePath();
            painter.Fill();
            painter.fillColor = color;
            RoundedBar(painter, P(centre - 0.3f, 0.52f), P(centre + 0.3f, 0.62f));
            painter.BeginPath();
            painter.MoveTo(P(centre - 0.25f, 0.62f));
            painter.LineTo(P(centre + 0.25f, 0.62f));
            painter.LineTo(P(centre + 0.18f, 0.94f));
            painter.LineTo(P(centre - 0.18f, 0.94f));
            painter.ClosePath();
            painter.Fill();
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
