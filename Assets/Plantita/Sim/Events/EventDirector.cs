using System;
using System.Collections.Generic;
using System.Linq;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Sim.Events
{
    /// <summary>
    /// Offers nursery-wide events. Each Monday it may pick one, by weight, from the events the nursery's tier and the
    /// season allow and that aren't already open or cooling down. It leans towards free plants when the nursery is
    /// struggling and towards bad news and opportunities when it's comfortable. Seeded, so a game replays the same.
    /// </summary>
    public sealed class EventDirector
    {
        private readonly Nursery nursery;
        private readonly IEventSettings settings;
        private readonly List<IEventDefinition> definitions;
        private readonly Random random;
        private readonly List<ActiveEvent> active = new List<ActiveEvent>();
        private readonly Dictionary<IEventDefinition, int> endedInWeek = new Dictionary<IEventDefinition, int>();

        internal EventDirector(Nursery nursery, IEventSettings settings, IEnumerable<IEventDefinition> definitions, int seed)
        {
            this.nursery = nursery;
            this.settings = settings;
            this.definitions = (definitions ?? Enumerable.Empty<IEventDefinition>()).Where(d => d != null).ToList();
            random = new Random(seed);
        }

        public IReadOnlyList<IEventDefinition> All => definitions;

        /// <summary>Events in the stack, oldest first.</summary>
        public IReadOnlyList<ActiveEvent> Active => active;

        /// <summary>Days since the game began, with the fraction of today.</summary>
        public double Now => nursery.Calendar.DaysElapsed + nursery.Day.DayProgress;

        public event Action<ActiveEvent> Offered;

        /// <summary>Raised when an event leaves the stack: answered, read or missed.</summary>
        public event Action<ActiveEvent> Ended;

        /// <summary>Whether the nursery is short of money with next to nothing growing.</summary>
        public bool IsStruggling =>
            nursery.Wallet.Balance < settings.StrugglingBalance &&
            nursery.Glasshouse.Slots.Count(s => s.Tray != null) <= 1;

        public bool IsComfortable => nursery.Wallet.Balance > settings.ComfortableBalance;

        /// <summary>Whether the director could offer this event now.</summary>
        public bool CanHappen(IEventDefinition definition) =>
            nursery.Tiers.Allows(definition.Tier) &&
            definition.HappensIn(nursery.Calendar.Season) &&
            !active.Any(a => a.Definition == definition) &&
            (!endedInWeek.TryGetValue(definition, out var week) || nursery.Calendar.WeekNumber >= week + definition.CooldownWeeks);

        /// <summary>The weight the director gives this event now, after leaning for how the nursery is doing.</summary>
        public double WeightOf(IEventDefinition definition)
        {
            var weight = Math.Max(0, definition.Weight);
            if (definition.GivesPlants() && IsStruggling)
                weight *= Math.Max(0, settings.FreePlantWeightWhenStruggling);
            if (definition.Mood != EventMood.Good && IsComfortable)
                weight *= Math.Max(0, settings.HardTimesWeightWhenComfortable);
            return weight;
        }

        /// <summary>Puts an event in the stack now and applies its arrival effects. For the director, debug and tests.</summary>
        public ActiveEvent Offer(IEventDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            var picks = new Dictionary<(int, int), IReadOnlyList<ISpeciesDefinition>>();
            for (var c = 0; c < definition.Choices.Count; c++)
            {
                var effects = definition.Choices[c].Effects;
                for (var e = 0; e < effects.Count; e++)
                {
                    var effect = effects[e];
                    if (!effect.PlacesPlants || effect.Species.Count == 0)
                        continue;
                    var count = effect.Kind == EventEffectKind.FreeMotherPlant ? 1 : Math.Max(1, effect.Count);
                    var list = new List<ISpeciesDefinition>();
                    for (var i = 0; i < count; i++)
                        list.Add(effect.Species[random.Next(effect.Species.Count)]);
                    picks[(c, e)] = list;
                }
            }

            var offered = new ActiveEvent(definition, Now, picks);
            active.Add(offered);
            Apply(definition.ArrivalEffects, offered, -1);
            Offered?.Invoke(offered);
            return offered;
        }

        public bool CanAfford(ActiveEvent offered, int choice) =>
            choice >= 0 && choice < offered.Definition.Choices.Count &&
            nursery.Wallet.Money >= offered.Definition.Choices[choice].Cost;

        /// <summary>Whether a choice that gives plants has room for at least one. Always true for other choices.</summary>
        public bool HasRoomFor(ActiveEvent offered, int choice) =>
            offered.SlotsNeeded(choice) == 0 || nursery.Glasshouse.CountEmptySlots() > 0;

        /// <summary>Answers an event. Plants that don't fit in the empty slots are left behind.</summary>
        public EventChoiceResult TryChoose(ActiveEvent offered, int choice)
        {
            if (offered == null || !offered.IsOpen || !active.Contains(offered) ||
                choice < 0 || choice >= offered.Definition.Choices.Count)
                return EventChoiceResult.NotOpen;
            if (!HasRoomFor(offered, choice))
                return EventChoiceResult.NoRoom;

            var picked = offered.Definition.Choices[choice];
            if (picked.Cost > 0 && !nursery.Wallet.TrySpend(picked.Cost, MoneyReason.Events))
                return EventChoiceResult.NotEnoughMoney;

            offered.ChosenIndex = choice;
            Apply(picked.Effects, offered, choice);
            End(offered, ActiveEventState.Chosen);
            return EventChoiceResult.Done;
        }

        /// <summary>Marks a warning as read and takes it out of the stack.</summary>
        public bool Acknowledge(ActiveEvent offered)
        {
            if (offered == null || !offered.IsOpen || !offered.IsWarning || !active.Contains(offered))
                return false;
            End(offered, ActiveEventState.Acknowledged);
            return true;
        }

        /// <summary>Called at the start of each day: times out events, then on Mondays may offer a new one.</summary>
        internal void OnDayStarted()
        {
            var now = Now;
            foreach (var due in active.Where(a => now >= a.ExpiresAt).ToList())
            {
                Apply(due.Definition.MissedEffects, due, -1);
                End(due, ActiveEventState.Missed);
            }

            if (nursery.Calendar.Weekday != Weekday.Monday || definitions.Count == 0)
                return;

            // Both numbers are drawn every Monday so the sequence doesn't depend on what was eligible.
            var roll = random.NextDouble();
            var pick = random.NextDouble();
            if (roll >= settings.EventChancePerWeek)
                return;

            var candidates = definitions.Where(CanHappen).Select(d => (definition: d, weight: WeightOf(d)))
                .Where(c => c.weight > 0).ToList();
            var total = candidates.Sum(c => c.weight);
            if (total <= 0)
                return;

            var target = pick * total;
            foreach (var (definition, weight) in candidates)
            {
                target -= weight;
                if (target < 0)
                {
                    Offer(definition);
                    return;
                }
            }
            Offer(candidates[candidates.Count - 1].definition);
        }

        private void End(ActiveEvent offered, ActiveEventState state)
        {
            offered.State = state;
            active.Remove(offered);
            endedInWeek[offered.Definition] = nursery.Calendar.WeekNumber;
            Ended?.Invoke(offered);
        }

        private void Apply(IReadOnlyList<EventEffect> effects, ActiveEvent offered, int choice)
        {
            for (var i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];
                switch (effect.Kind)
                {
                    case EventEffectKind.FreeTrays:
                        foreach (var species in offered.PicksFor(choice, i))
                        {
                            var slot = FirstEmptySlot();
                            if (slot == null)
                                break;
                            nursery.Glasshouse.TryPlaceFreeGrownTray(slot.Coord, species, effect.Stage,
                                Math.Max(1, species.GetPlantsPerSlot(effect.Stage)), effect.Amount);
                        }
                        break;
                    case EventEffectKind.FreeMotherPlant:
                        foreach (var species in offered.PicksFor(choice, i))
                        {
                            var slot = FirstEmptySlot();
                            if (slot != null)
                                nursery.Glasshouse.TryPlaceFreeMotherPlant(slot.Coord, species);
                        }
                        break;
                    case EventEffectKind.EnergyPriceRise:
                        nursery.Energy.StartPriceRise((effect.Days + Calendar.DaysPerWeek - 1) / Calendar.DaysPerWeek);
                        break;
                    default:
                        nursery.Effects.Start(effect.Kind, effect.Amount, effect.Days);
                        break;
                }
            }
        }

        private BenchSlot FirstEmptySlot() =>
            nursery.Glasshouse.FindNearestEmptySlots(new SlotCoord(0, 0), 1).FirstOrDefault();
    }
}
