using System;
using System.Collections.Generic;
using System.Linq;

namespace Plantita.Sim.Progression
{
    /// <summary>A step up in the nursery's standing, reached by meeting every one of its requirements.</summary>
    public interface ITierDefinition
    {
        /// <summary>1 for the tier every nursery starts at, counting up.</summary>
        int Number { get; }

        string DisplayName { get; }

        IReadOnlyList<IRequirement> Requirements { get; }

        /// <summary>Whether supermarkets post orders from this tier on.</summary>
        bool OpensSupermarkets { get; }
    }

    /// <summary>
    /// The nursery's tier. It starts at the lowest and steps up one at a time as the next tier's requirements are all met;
    /// a tier once reached is never lost. Species, upgrades and supermarkets are gated by tier number. With no tiers
    /// defined nothing is gated.
    /// </summary>
    public sealed class NurseryTiers
    {
        private readonly List<ITierDefinition> tiers;
        private int reachedIndex;

        public NurseryTiers(IEnumerable<ITierDefinition> tiers)
        {
            this.tiers = (tiers ?? Enumerable.Empty<ITierDefinition>()).Where(t => t != null).OrderBy(t => t.Number).ToList();
        }

        public IReadOnlyList<ITierDefinition> All => tiers;

        /// <summary>Whether tiers are in play at all. Without them everything is open.</summary>
        public bool IsGating => tiers.Count > 0;

        public ITierDefinition Current => IsGating ? tiers[reachedIndex] : null;

        /// <summary>The tier being worked towards, or null at the top.</summary>
        public ITierDefinition Next => IsGating && reachedIndex + 1 < tiers.Count ? tiers[reachedIndex + 1] : null;

        public int CurrentNumber => Current?.Number ?? int.MaxValue;

        /// <summary>Raised after the nursery steps up, with the tier it reached.</summary>
        public event Action<ITierDefinition> Promoted;

        /// <summary>The tier with this number, or null.</summary>
        public ITierDefinition Find(int number) => tiers.FirstOrDefault(t => t.Number == number);

        /// <summary>Whether something that needs this tier number is open to the nursery yet.</summary>
        public bool Allows(int tierNumber) => tierNumber <= CurrentNumber;

        /// <summary>Whether supermarkets deal with the nursery yet.</summary>
        public bool SupermarketsOpen
        {
            get
            {
                if (!IsGating)
                    return true;
                for (var i = 0; i <= reachedIndex; i++)
                    if (tiers[i].OpensSupermarkets)
                        return true;
                return false;
            }
        }

        /// <summary>
        /// Sets the nursery straight to the tier with this number, without raising Promoted. For debug tools and tests.
        /// </summary>
        public void Reach(int number)
        {
            var index = tiers.FindIndex(t => t.Number == number);
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(number), number, "No tier has this number.");
            reachedIndex = index;
        }

        /// <summary>Steps up through every tier whose requirements are all met, one at a time.</summary>
        public void Check(Nursery nursery)
        {
            while (Next != null && Next.Requirements.All(r => r.IsMet(nursery)))
            {
                reachedIndex++;
                Promoted?.Invoke(Current);
            }
        }
    }
}
