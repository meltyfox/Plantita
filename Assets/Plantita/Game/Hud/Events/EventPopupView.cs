using System.Collections.Generic;
using Plantita.Sim.Events;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Events
{
    /// <summary>
    /// The popup a tapped alert card opens: the event's story and a button per choice, each saying what it costs and
    /// needs. A warning has one "Got it" button. Not now closes it and leaves the card in the stack. The game pauses
    /// while it's open.
    /// </summary>
    public sealed class EventPopupView
    {
        private const string HiddenClass = "hidden";

        private readonly VisualElement element;
        private readonly GlyphIcon icon;
        private readonly Label title;
        private readonly Label story;
        private readonly VisualElement choices;
        private readonly Button notNow;
        private readonly EventDirector director;
        private readonly List<Button> choiceButtons = new List<Button>();

        public EventPopupView(VisualElement element, EventDirector director)
        {
            this.element = element;
            this.director = director;
            icon = element.Q<GlyphIcon>("event-icon");
            title = element.Q<Label>("event-title");
            story = element.Q<Label>("event-story");
            choices = element.Q("event-choices");
            notNow = element.Q<Button>("event-not-now");
            notNow.clicked += Close;
        }

        public bool IsOpen => !element.ClassListContains(HiddenClass);
        public ActiveEvent Event { get; private set; }
        public string TitleText => title.text;
        public string StoryText => story.text;
        public IReadOnlyList<Button> ChoiceButtons => choiceButtons;
        public Button NotNowButton => notNow;

        public event System.Action Opened;

        /// <summary>Raised after it closes, chosen or not.</summary>
        public event System.Action Closed;

        /// <summary>Raised after a choice is made, with the event and what happened.</summary>
        public event System.Action<ActiveEvent, EventChoiceResult> Chose;

        public void Open(ActiveEvent offered, Glyph glyph)
        {
            Event = offered;
            var definition = offered.Definition;
            icon.Glyph = glyph;
            icon.EnableInClassList("event-popup__icon--good", definition.Mood == EventMood.Good);
            icon.EnableInClassList("event-popup__icon--bad", definition.Mood == EventMood.Bad);
            icon.EnableInClassList("event-popup__icon--opportunity", definition.Mood == EventMood.Opportunity);
            title.text = definition.DisplayName;
            story.text = definition.Story;

            choices.Clear();
            choiceButtons.Clear();
            if (offered.IsWarning)
            {
                AddChoice(HudText.EventGotIt, "", true, () => Acknowledge(offered));
            }
            else
            {
                for (var i = 0; i < definition.Choices.Count; i++)
                {
                    var index = i;
                    var choice = definition.Choices[i];
                    var canAfford = director.CanAfford(offered, i);
                    var hasRoom = director.HasRoomFor(offered, i);
                    var detail = HudText.EventChoiceDetail(choice.Cost, offered.PlantsFrom(i), canAfford, hasRoom);
                    AddChoice(choice.Label, detail, canAfford && hasRoom, () => Choose(offered, index));
                }
            }
            notNow.EnableInClassList(HiddenClass, offered.IsWarning);

            var wasOpen = IsOpen;
            element.RemoveFromClassList(HiddenClass);
            if (!wasOpen)
                Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            element.AddToClassList(HiddenClass);
            Event = null;
            Closed?.Invoke();
        }

        private void AddChoice(string label, string detail, bool enabled, System.Action onClick)
        {
            var button = new Button(onClick) { focusable = false };
            button.AddToClassList("event-choice");
            var name = new Label(label);
            name.AddToClassList("event-choice__label");
            button.Add(name);
            if (!string.IsNullOrEmpty(detail))
            {
                var line = new Label(detail);
                line.AddToClassList("event-choice__detail");
                button.Add(line);
            }
            button.SetEnabled(enabled);
            choices.Add(button);
            choiceButtons.Add(button);
        }

        private void Choose(ActiveEvent offered, int index)
        {
            var result = director.TryChoose(offered, index);
            Close();
            Chose?.Invoke(offered, result);
        }

        private void Acknowledge(ActiveEvent offered)
        {
            director.Acknowledge(offered);
            Close();
        }
    }
}
