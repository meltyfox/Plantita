using System;
using System.Collections.Generic;
using Plantita.Game.Hud;
using Plantita.Game.Plants;
using Plantita.Sim.Events;
using Plantita.Sim.Plants;
using UnityEngine;

namespace Plantita.Game.Events
{
    /// <summary>
    /// One event the director can put in the alert stack, tunable in the Inspector during Play. Money is pence, times
    /// are days. See EventEffectKind for what each effect's numbers mean. An event with no choices is a warning.
    /// </summary>
    [CreateAssetMenu(fileName = "Event", menuName = "Plantita/Event")]
    public sealed class EventDefinition : ScriptableObject, IEventDefinition
    {
        [Serializable]
        private struct EffectEntry
        {
            public EventEffectKind kind;

            [Tooltip("Free trays: past care, 0 to 1. Discount: price multiplier. Weather: °C or drying multiplier.")]
            public float amount;

            [Tooltip("Days it lasts, for effects that last.")]
            public int days;

            [Tooltip("Free trays: how many trays.")]
            public int count;

            [Tooltip("Free plants: each tray or mother plant is one of these, picked when the event arrives.")]
            public SpeciesDefinition[] species;

            [Tooltip("Free trays: the stage they arrive at, Liner or Finished.")]
            public GrowthStage stage;
        }

        [Serializable]
        private struct ChoiceEntry
        {
            public string label;

            [Min(0)] public int cost;

            public EffectEntry[] effects;
        }

        private sealed class Choice : IEventChoice
        {
            public string Label { get; set; }
            public int Cost { get; set; }
            public IReadOnlyList<EventEffect> Effects { get; set; }
        }

        [Tooltip("Stable key for saves and telemetry. Never change it once used.")]
        [SerializeField] private string id = "new-event";

        [SerializeField] private string displayName = "New Event";

        [Tooltip("The full story in the popup.")]
        [TextArea(3, 6)] [SerializeField] private string story;

        [SerializeField] private EventMood mood = EventMood.Good;

        [Tooltip("The only thing its card in the stack shows.")]
        [SerializeField] private Glyph icon = Glyph.Leaf;

        [Tooltip("Days to answer it, or for a warning, days it stays in the stack.")]
        [SerializeField, Min(1)] private int timeoutDays = 14;

        [Tooltip("How likely it is to be picked over the other events that can happen.")]
        [SerializeField, Min(0)] private float weight = 1;

        [Tooltip("Nursery tier it can happen from.")]
        [SerializeField, Min(1)] private int tier = 1;

        [Tooltip("Seasons it can happen in. Nothing ticked means any.")]
        [SerializeField] private EventSeasons seasons;

        [Tooltip("Weeks after it ends before it can happen again.")]
        [SerializeField, Min(0)] private int cooldownWeeks = 8;

        [Tooltip("Happen as soon as it arrives, answered or not.")]
        [SerializeField] private EffectEntry[] arrivalEffects = Array.Empty<EffectEntry>();

        [Tooltip("The answers the player can give. None makes it a warning.")]
        [SerializeField] private ChoiceEntry[] choices = Array.Empty<ChoiceEntry>();

        [Tooltip("Happen if it times out unanswered.")]
        [SerializeField] private EffectEntry[] missedEffects = Array.Empty<EffectEntry>();

        private List<EventEffect> cachedArrival;
        private List<IEventChoice> cachedChoices;
        private List<EventEffect> cachedMissed;

        public string Id => id;
        public string DisplayName => displayName;
        public string Story => story;
        public EventMood Mood => mood;
        public Glyph Icon => icon;
        public int TimeoutDays => timeoutDays;
        public double Weight => weight;
        public int Tier => tier;
        public EventSeasons Seasons => seasons;
        public int CooldownWeeks => cooldownWeeks;

        public IReadOnlyList<EventEffect> ArrivalEffects => cachedArrival ??= Build(arrivalEffects);
        public IReadOnlyList<EventEffect> MissedEffects => cachedMissed ??= Build(missedEffects);

        public IReadOnlyList<IEventChoice> Choices
        {
            get
            {
                if (cachedChoices != null)
                    return cachedChoices;
                cachedChoices = new List<IEventChoice>();
                if (choices != null)
                    foreach (var entry in choices)
                        cachedChoices.Add(new Choice { Label = entry.label, Cost = entry.cost, Effects = Build(entry.effects) });
                return cachedChoices;
            }
        }

        private static List<EventEffect> Build(EffectEntry[] entries)
        {
            var list = new List<EventEffect>();
            if (entries == null)
                return list;
            foreach (var entry in entries)
            {
                var species = new List<ISpeciesDefinition>();
                if (entry.species != null)
                    foreach (var each in entry.species)
                        if (each != null)
                            species.Add(each);
                list.Add(new EventEffect(entry.kind, entry.amount, entry.days, Math.Max(1, entry.count), species, entry.stage));
            }
            return list;
        }

        private void OnValidate()
        {
            cachedArrival = null;
            cachedChoices = null;
            cachedMissed = null;
        }
    }
}
