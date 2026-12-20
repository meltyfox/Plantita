using System;
using System.Collections.Generic;
using Plantita.Sim.Economy;

namespace Plantita.Sim.Progression
{
    /// <summary>
    /// One line of a tier's checklist. Each reports how far along the nursery is as a current and target number, so the
    /// tier panel can show progress for any requirement without knowing its type.
    /// </summary>
    public interface IRequirement
    {
        int Current(Nursery nursery);
        int Target { get; }
    }

    public static class RequirementExtensions
    {
        public static bool IsMet(this IRequirement requirement, Nursery nursery) =>
            requirement.Current(nursery) >= requirement.Target;
    }

    public sealed class ReputationAtLeast : IRequirement
    {
        public ReputationAtLeast(ReputationTrack track, int target)
        {
            Track = track;
            Target = target;
        }

        public ReputationTrack Track { get; }
        public int Target { get; }
        public int Current(Nursery nursery) => nursery.Reputation[Track];
    }

    /// <summary>Owns at least one of these upgrades, by id: one id for "owns insulation", several for "a boiler or a screen".</summary>
    public sealed class OwnsUpgrade : IRequirement
    {
        public OwnsUpgrade(IEnumerable<string> anyOfIds) =>
            AnyOfIds = new List<string>(anyOfIds ?? throw new ArgumentNullException(nameof(anyOfIds)));

        public IReadOnlyList<string> AnyOfIds { get; }
        public int Target => 1;

        public int Current(Nursery nursery)
        {
            foreach (var id in AnyOfIds)
                if (nursery.Upgrades.Owns(id))
                    return 1;
            return 0;
        }
    }

    public sealed class BenchSlotsAtLeast : IRequirement
    {
        public BenchSlotsAtLeast(int target) => Target = target;

        public int Target { get; }
        public int Current(Nursery nursery) => nursery.Glasshouse.CountOwnedSlots();
    }

    /// <summary>Money taken from sales since the game began, in pence.</summary>
    public sealed class LifetimeSalesAtLeast : IRequirement
    {
        public LifetimeSalesAtLeast(int targetPence) => Target = targetPence;

        public int Target { get; }
        public int Current(Nursery nursery) => nursery.LifetimeSales;
    }
}
