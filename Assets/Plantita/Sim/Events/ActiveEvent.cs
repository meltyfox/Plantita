using System;
using System.Collections.Generic;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Events
{
    public enum ActiveEventState
    {
        /// <summary>In the stack, waiting for an answer.</summary>
        Open,

        /// <summary>The player picked a choice.</summary>
        Chosen,

        /// <summary>The player read a warning.</summary>
        Acknowledged,

        /// <summary>It timed out unanswered.</summary>
        Missed,
    }

    public enum EventChoiceResult
    {
        Done,
        NotEnoughMoney,

        /// <summary>The choice gives plants and there's no empty bench slot for any of them.</summary>
        NoRoom,

        /// <summary>The event isn't open any more, or there's no such choice.</summary>
        NotOpen,
    }

    /// <summary>An event the director has offered, with the species it picked for any free plants.</summary>
    public sealed class ActiveEvent
    {
        private readonly Dictionary<(int choice, int effect), IReadOnlyList<ISpeciesDefinition>> picks;

        internal ActiveEvent(IEventDefinition definition, double offeredAt,
            Dictionary<(int choice, int effect), IReadOnlyList<ISpeciesDefinition>> picks)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            OfferedAt = offeredAt;
            ExpiresAt = offeredAt + Math.Max(1, definition.TimeoutDays);
            this.picks = picks;
        }

        public IEventDefinition Definition { get; }

        /// <summary>Days since the game began when it was offered.</summary>
        public double OfferedAt { get; }

        /// <summary>Days since the game began when it times out.</summary>
        public double ExpiresAt { get; }

        public ActiveEventState State { get; internal set; }

        /// <summary>The choice the player picked, or -1.</summary>
        public int ChosenIndex { get; internal set; } = -1;

        public bool IsOpen => State == ActiveEventState.Open;
        public bool IsWarning => Definition.IsWarning();

        /// <summary>1 when just offered, down to 0 when it times out.</summary>
        public double TimeLeft(double now) =>
            Math.Max(0, Math.Min(1, (ExpiresAt - now) / Math.Max(1e-9, ExpiresAt - OfferedAt)));

        /// <summary>The species picked for each plant of a choice's effect: one per tray, or one for a mother plant.</summary>
        public IReadOnlyList<ISpeciesDefinition> PicksFor(int choice, int effect) =>
            picks.TryGetValue((choice, effect), out var list) ? list : Array.Empty<ISpeciesDefinition>();

        /// <summary>Every species a choice gives, in the order they'd be placed.</summary>
        public IReadOnlyList<ISpeciesDefinition> PlantsFrom(int choice)
        {
            var all = new List<ISpeciesDefinition>();
            if (choice < 0 || choice >= Definition.Choices.Count)
                return all;
            var effects = Definition.Choices[choice].Effects;
            for (var i = 0; i < effects.Count; i++)
                all.AddRange(PicksFor(choice, i));
            return all;
        }

        /// <summary>Bench slots a choice needs to place everything it gives.</summary>
        public int SlotsNeeded(int choice) => PlantsFrom(choice).Count;
    }
}
