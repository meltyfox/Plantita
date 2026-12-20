using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Progression
{
    /// <summary>
    /// The card that celebrates reaching a new tier and lists what it opened. The game pauses while it's up, as for any
    /// popup that wants reading; Carry on closes it and puts the speed back.
    /// </summary>
    public sealed class PromotionPopupView
    {
        private readonly VisualElement element;
        private readonly Label title;
        private readonly VisualElement lines;

        public PromotionPopupView(VisualElement element)
        {
            this.element = element;
            title = element.Q<Label>("promotion-title");
            lines = element.Q("promotion-lines");
            Button = element.Q<Button>("promotion-close");
            Button.clicked += Close;
        }

        public Button Button { get; }
        public bool IsOpen => !element.ClassListContains("hidden");
        public string TitleText => title.text;

        /// <summary>The headings and items shown, top to bottom.</summary>
        public IEnumerable<string> Lines
        {
            get
            {
                foreach (var child in lines.Children())
                    if (child is Label label)
                        yield return label.text;
            }
        }

        /// <summary>Raised after the popup closes.</summary>
        public event System.Action Closed;

        /// <summary>Opens with a heading and sections of (heading, items) lines; a section with no items is left out.</summary>
        public void Open(string heading, IEnumerable<(string heading, string body)> sections)
        {
            title.text = heading;
            lines.Clear();
            foreach (var (sectionHeading, body) in sections)
            {
                if (string.IsNullOrEmpty(body))
                    continue;
                if (!string.IsNullOrEmpty(sectionHeading))
                {
                    var h = new Label(sectionHeading);
                    h.AddToClassList("promotion__heading");
                    lines.Add(h);
                }
                var b = new Label(body);
                b.AddToClassList("promotion__body");
                lines.Add(b);
            }
            element.RemoveFromClassList("hidden");
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            element.AddToClassList("hidden");
            Closed?.Invoke();
        }
    }
}
