using System.Collections.Generic;
using Plantita.Sim.Events;

namespace Plantita.Tests.EditMode
{
    internal sealed class FakeChoice : IEventChoice
    {
        public FakeChoice(string label, int cost = 0, params EventEffect[] effects)
        {
            Label = label;
            Cost = cost;
            Effects = effects;
        }

        public string Label { get; }
        public int Cost { get; }
        public IReadOnlyList<EventEffect> Effects { get; }
    }

    internal sealed class FakeEvent : IEventDefinition
    {
        public FakeEvent(string id, params IEventChoice[] choices)
        {
            Id = id;
            Choices = choices;
        }

        public string Id { get; }
        public string DisplayName => Id;
        public string Story => $"The {Id} story.";
        public EventMood Mood { get; set; } = EventMood.Good;
        public int TimeoutDays { get; set; } = 14;
        public double Weight { get; set; } = 1;
        public int Tier { get; set; } = 1;
        public EventSeasons Seasons { get; set; } = EventSeasons.Any;
        public int CooldownWeeks { get; set; }
        public IReadOnlyList<EventEffect> ArrivalEffects { get; set; } = new EventEffect[0];
        public IReadOnlyList<IEventChoice> Choices { get; }
        public IReadOnlyList<EventEffect> MissedEffects { get; set; } = new EventEffect[0];
    }
}
