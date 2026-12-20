using Plantita.Sim.Events;
using UnityEngine;
using UnityEngine.UIElements;
using HudGlyph = Plantita.Game.Hud.Glyph;

namespace Plantita.Game.Hud.Events
{
    /// <summary>
    /// One event's card in the alert stack: just its icon, with a ring round the edge that empties as its time runs
    /// out. The ring's colour comes from the USS --ring-color property; warnings have no ring.
    /// </summary>
    public sealed class AlertCard : Button
    {
        public const string CardClass = "alert-card";
        public const string JiggleClass = "alert-card--jiggle";
        public const string DoneClass = "alert-card--done";
        public const string GoneClass = "alert-card--gone";

        private static readonly CustomStyleProperty<Color> RingColorProperty = new CustomStyleProperty<Color>("--ring-color");

        private readonly GlyphIcon icon;
        private readonly GlyphIcon tick;
        private Color ringColor = Color.red;
        private float timeLeft = 1;

        public AlertCard(ActiveEvent offered, HudGlyph glyph)
        {
            Event = offered;
            focusable = false;
            AddToClassList(CardClass);
            AddToClassList("alert-card--" + offered.Definition.Mood.ToString().ToLowerInvariant());
            tooltip = offered.Definition.DisplayName;

            icon = new GlyphIcon { Glyph = glyph };
            icon.AddToClassList("alert-card__icon");
            Add(icon);
            tick = new GlyphIcon { Glyph = HudGlyph.Tick };
            tick.AddToClassList("alert-card__tick");
            Add(tick);

            generateVisualContent += DrawRing;
            RegisterCallback<CustomStyleResolvedEvent>(e =>
            {
                if (e.customStyle.TryGetValue(RingColorProperty, out var value))
                    ringColor = value;
                MarkDirtyRepaint();
            });
        }

        public ActiveEvent Event { get; }

        public HudGlyph Icon => icon.Glyph;

        /// <summary>1 to 0: how much of the ring is left.</summary>
        public float TimeLeft
        {
            get => timeLeft;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Abs(value - timeLeft) < 0.002f)
                    return;
                timeLeft = value;
                MarkDirtyRepaint();
            }
        }

        public bool ShowsRing => !Event.IsWarning && !ClassListContains(DoneClass);

        private void DrawRing(MeshGenerationContext context)
        {
            if (!ShowsRing || timeLeft <= 0)
                return;

            var rect = contentRect;
            var width = Mathf.Max(2, rect.width * 0.07f);
            var radius = Mathf.Min(rect.width, rect.height) * 0.5f - width * 0.5f;
            if (radius <= 0)
                return;

            var painter = context.painter2D;
            painter.strokeColor = ringColor;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            // From twelve o'clock, clockwise, as far as the time left.
            painter.Arc(rect.center, radius, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * timeLeft));
            painter.Stroke();
        }
    }
}
