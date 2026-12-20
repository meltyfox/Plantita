using System.Collections.Generic;
using Plantita.Game.Greenhouse;
using Plantita.Sim.Greenhouse;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// A small icon bubble over each slot that needs something, showing only its most urgent alert, with a tail pointing
    /// down at the tray. It springs in when an alert appears and goes when the need is met. Bubbles never pause the game
    /// and never take taps: they sit under the HUD panels and ignore picking, so a tap still reaches the slot.
    /// </summary>
    public sealed class SlotBubblesView
    {
        public const string BubbleClass = "bubble";
        private const string HiddenClass = "hidden";

        // Above the tallest finished plants, so the bubble doesn't hide the tray it's about.
        private static readonly Vector3 BubbleOffset = new Vector3(0, 1.05f, 0);

        private const float AppearSeconds = 0.6f;

        private readonly Camera viewCamera;
        private readonly List<Bubble> bubbles = new List<Bubble>();

        private sealed class Bubble
        {
            public BenchSlotView Slot;
            public VisualElement Element;
            public GlyphIcon Icon;
            public SlotAlert Shown = (SlotAlert)(-1);
        }

        public SlotBubblesView(VisualElement layer, Camera viewCamera, IEnumerable<BenchSlotView> slots)
        {
            this.viewCamera = viewCamera;
            layer.Clear();
            foreach (var slot in slots)
            {
                var element = new VisualElement { name = $"bubble-{slot.Slot.Coord.X}-{slot.Slot.Coord.Z}", pickingMode = PickingMode.Ignore };
                element.AddToClassList(BubbleClass);
                var circle = new VisualElement { pickingMode = PickingMode.Ignore };
                circle.AddToClassList("bubble__circle");
                var icon = new GlyphIcon();
                circle.Add(icon);
                // An exclamation mark that only a dry tray's bubble shows, so dry reads differently from thirsty without colour.
                var mark = new Label("!") { pickingMode = PickingMode.Ignore };
                mark.AddToClassList("bubble__mark");
                circle.Add(mark);
                element.Add(circle);
                element.Add(new BubbleTail());
                layer.Add(element);
                bubbles.Add(new Bubble { Slot = slot, Element = element, Icon = icon });
            }
        }

        public VisualElement BubbleFor(BenchSlotView slot) => bubbles.Find(b => b.Slot == slot)?.Element;

        /// <summary>The alert a slot's bubble shows, None when hidden.</summary>
        public SlotAlert ShownAlertFor(BenchSlotView slot)
        {
            var bubble = bubbles.Find(b => b.Slot == slot);
            return bubble == null || bubble.Shown < 0 ? SlotAlert.None : bubble.Shown;
        }

        /// <summary>Called every frame: alerts change with the sim, and positions with the camera and screen shape.</summary>
        public void Refresh()
        {
            foreach (var bubble in bubbles)
            {
                var alert = SlotAlerts.MostUrgent(bubble.Slot.Slot);
                if (alert != bubble.Shown)
                {
                    // Only a bubble popping up springs in; one that swaps to a more urgent alert just changes icon.
                    var appeared = bubble.Shown <= SlotAlert.None;
                    if (bubble.Shown >= 0)
                        bubble.Element.RemoveFromClassList(ClassFor(bubble.Shown));
                    bubble.Shown = alert;
                    bubble.Element.AddToClassList(ClassFor(alert));
                    bubble.Element.EnableInClassList(HiddenClass, alert == SlotAlert.None);
                    bubble.Icon.Glyph = GlyphFor(alert);
                    if (alert != SlotAlert.None && appeared)
                        ScaleIn.Play(bubble.Element, AppearSeconds, Easing.OutElastic);
                }

                if (alert == SlotAlert.None || viewCamera == null || bubble.Element.panel == null)
                    continue;

                // Through the viewport rather than screen pixels, so it holds when the camera or the panel renders to a
                // texture whose size differs from the window's.
                var viewport = viewCamera.WorldToViewportPoint(bubble.Slot.transform.position + BubbleOffset);
                var panelSize = bubble.Element.panel.visualTree.layout.size;
                bubble.Element.style.left = viewport.x * panelSize.x;
                bubble.Element.style.top = (1 - viewport.y) * panelSize.y;
            }
        }

        private static string ClassFor(SlotAlert alert) => $"{BubbleClass}--{alert.ToString().ToLowerInvariant()}";

        private static Glyph GlyphFor(SlotAlert alert) => alert switch
        {
            SlotAlert.ReadyToSell => Glyph.Coin,
            SlotAlert.ReadyToPotOn => Glyph.Pot,
            SlotAlert.CuttingsReady => Glyph.Scissors,
            SlotAlert.Dry => Glyph.Drop,
            SlotAlert.Thirsty => Glyph.Drop,
            SlotAlert.TooCold => Glyph.Snowflake,
            SlotAlert.TooHot => Glyph.Flame,
            SlotAlert.Stressed => Glyph.FallingLeaf,
            _ => Glyph.None,
        };
    }
}
