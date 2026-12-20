using System;

namespace Plantita.Sim.Economy
{
    /// <summary>Who trusts the nursery: each earned and lost separately.</summary>
    public enum ReputationTrack
    {
        /// <summary>Filled supermarket orders. Raises supermarket order sizes.</summary>
        Supermarket,

        /// <summary>Filled local shop orders.</summary>
        Independent,

        /// <summary>Plants sold straight to the public, at the market and in the shop.</summary>
        Customer,

        /// <summary>The trade account: buying stock regularly and paying bills on time. Falls while overdrawn.</summary>
        Supplier,
    }

    /// <summary>The nursery's four reputation scores, each never below zero.</summary>
    public sealed class Reputation
    {
        private readonly int[] values = new int[Enum.GetValues(typeof(ReputationTrack)).Length];

        public int this[ReputationTrack track] => values[(int)track];

        /// <summary>Raised after a score changes, with its track and new value.</summary>
        public event Action<ReputationTrack, int> Changed;

        public void Change(ReputationTrack track, int delta)
        {
            var newValue = Math.Max(0, values[(int)track] + delta);
            if (newValue == values[(int)track])
                return;

            values[(int)track] = newValue;
            Changed?.Invoke(track, newValue);
        }
    }
}
