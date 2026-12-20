using System;
using System.Collections.Generic;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Events
{
    /// <summary>How an event is shown: good news, bad news, or a chance to take or leave.</summary>
    public enum EventMood
    {
        Good,
        Bad,
        Opportunity,
    }

    /// <summary>The seasons an event can happen in. None means any season.</summary>
    [Flags]
    public enum EventSeasons
    {
        Any = 0,
        Spring = 1 << 0,
        Summer = 1 << 1,
        Autumn = 1 << 2,
        Winter = 1 << 3,
    }

    /// <summary>What an event effect does. New kinds need code; new events built from these kinds don't.</summary>
    public enum EventEffectKind
    {
        /// <summary>Count trays, each of one species picked from Species, placed at Stage in empty bench slots.
        /// Amount is how well they were looked after before (0 to 1), which sets their starting stars.</summary>
        FreeTrays = 0,

        /// <summary>A mother plant of one species picked from Species, placed in an empty bench slot.</summary>
        FreeMotherPlant = 1,

        /// <summary>Plugs cost Amount times their price (0.5 is half price) for Days.</summary>
        PlugDiscount = 2,

        /// <summary>The energy supplier's price rise, for Days rounded up to whole weeks.</summary>
        EnergyPriceRise = 3,

        /// <summary>Adds Amount °C to the outside temperature for Days.</summary>
        OutsideTemperature = 4,

        /// <summary>Multiplies how fast trays dry out by Amount for Days.</summary>
        Drying = 5,

        /// <summary>The heating doesn't work for Days.</summary>
        HeatingBreakdown = 6,
    }

    /// <summary>One thing an event does, with the numbers its kind uses.</summary>
    public readonly struct EventEffect
    {
        public EventEffect(EventEffectKind kind, double amount = 0, int days = 0, int count = 1,
            IReadOnlyList<ISpeciesDefinition> species = null, GrowthStage stage = GrowthStage.Finished)
        {
            Kind = kind;
            Amount = amount;
            Days = days;
            Count = count;
            Species = species ?? Array.Empty<ISpeciesDefinition>();
            Stage = stage;
        }

        public EventEffectKind Kind { get; }
        public double Amount { get; }
        public int Days { get; }
        public int Count { get; }
        public IReadOnlyList<ISpeciesDefinition> Species { get; }
        public GrowthStage Stage { get; }

        /// <summary>Whether this effect puts plants on the benches, and so needs empty slots.</summary>
        public bool PlacesPlants => Kind == EventEffectKind.FreeTrays || Kind == EventEffectKind.FreeMotherPlant;
    }

    /// <summary>One of the answers the player can give an event.</summary>
    public interface IEventChoice
    {
        string Label { get; }

        /// <summary>Pence it costs to choose.</summary>
        int Cost { get; }

        IReadOnlyList<EventEffect> Effects { get; }
    }

    /// <summary>
    /// A nursery-wide situation the director can offer: free plants, a discount, bad weather, a breakdown. Arrival
    /// effects happen as soon as it's offered; the player then picks a choice before it times out, or the missed effects
    /// happen. An event with no choices is a warning the player only acknowledges.
    /// </summary>
    public interface IEventDefinition
    {
        string Id { get; }
        string DisplayName { get; }

        /// <summary>The full story shown when the player opens it.</summary>
        string Story { get; }

        EventMood Mood { get; }

        /// <summary>Days the player has to answer, or for a warning, days it stays in the stack.</summary>
        int TimeoutDays { get; }

        /// <summary>How likely the director is to pick it over other events that can happen.</summary>
        double Weight { get; }

        /// <summary>The nursery tier it can happen from.</summary>
        int Tier { get; }

        EventSeasons Seasons { get; }

        /// <summary>Weeks after it ends before it can happen again.</summary>
        int CooldownWeeks { get; }

        IReadOnlyList<EventEffect> ArrivalEffects { get; }
        IReadOnlyList<IEventChoice> Choices { get; }
        IReadOnlyList<EventEffect> MissedEffects { get; }
    }

    public static class EventDefinitionExtensions
    {
        public static bool IsWarning(this IEventDefinition definition) => definition.Choices.Count == 0;

        /// <summary>Whether any choice gives plants away, which the director favours for a struggling nursery.</summary>
        public static bool GivesPlants(this IEventDefinition definition)
        {
            foreach (var choice in definition.Choices)
            foreach (var effect in choice.Effects)
                if (effect.PlacesPlants)
                    return true;
            return false;
        }

        public static bool HappensIn(this IEventDefinition definition, Timing.Season season) =>
            definition.Seasons == EventSeasons.Any || (definition.Seasons & (EventSeasons)(1 << (int)season)) != 0;
    }
}
