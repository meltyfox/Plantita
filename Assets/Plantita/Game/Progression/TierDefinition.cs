using System;
using System.Collections.Generic;
using System.Linq;
using Plantita.Game.Upgrades;
using Plantita.Sim.Economy;
using Plantita.Sim.Progression;
using UnityEngine;

namespace Plantita.Game.Progression
{
    /// <summary>
    /// One nursery tier and the checklist that reaches it, tunable in the Inspector. Species and upgrades say which tier
    /// they need on their own assets; this only holds the requirements and whether supermarkets open.
    /// </summary>
    [CreateAssetMenu(fileName = "Tier", menuName = "Plantita/Nursery Tier")]
    public sealed class TierDefinition : ScriptableObject, ITierDefinition
    {
        public enum RequirementKind
        {
            ReputationAtLeast,
            OwnsUpgrade,
            BenchSlotsAtLeast,
            LifetimeSalesAtLeast,
        }

        [Serializable]
        private struct RequirementEntry
        {
            public RequirementKind kind;

            [Tooltip("Reputation requirements only.")]
            public ReputationTrack track;

            [Tooltip("Reputation points, bench slots, or pence of lifetime sales. Unused for upgrades.")]
            public int target;

            [Tooltip("Upgrade requirements only: owning any one of these meets it.")]
            public UpgradeDefinition[] anyOfUpgrades;
        }

        [Tooltip("1 for the tier every nursery starts at, counting up.")]
        [SerializeField, Min(1)] private int number = 1;

        [SerializeField] private string displayName = "New Tier";

        [Tooltip("Whether supermarkets post orders from this tier on.")]
        [SerializeField] private bool opensSupermarkets;

        [SerializeField] private RequirementEntry[] requirements = Array.Empty<RequirementEntry>();

        private List<IRequirement> cachedRequirements;

        public int Number => number;
        public string DisplayName => displayName;
        public bool OpensSupermarkets => opensSupermarkets;
        public IReadOnlyList<IRequirement> Requirements => cachedRequirements ??= BuildRequirements();

        private List<IRequirement> BuildRequirements()
        {
            var list = new List<IRequirement>();
            if (requirements == null)
                return list;

            foreach (var entry in requirements)
            {
                switch (entry.kind)
                {
                    case RequirementKind.ReputationAtLeast:
                        list.Add(new ReputationAtLeast(entry.track, entry.target));
                        break;
                    case RequirementKind.OwnsUpgrade:
                        list.Add(new OwnsUpgrade((entry.anyOfUpgrades ?? Array.Empty<UpgradeDefinition>())
                            .Where(u => u != null).Select(u => u.Id)));
                        break;
                    case RequirementKind.BenchSlotsAtLeast:
                        list.Add(new BenchSlotsAtLeast(entry.target));
                        break;
                    case RequirementKind.LifetimeSalesAtLeast:
                        list.Add(new LifetimeSalesAtLeast(entry.target));
                        break;
                }
            }
            return list;
        }

        private void OnValidate() => cachedRequirements = null;
    }
}
