using System;

namespace Plantita.Sim.Economy
{
    /// <summary>How much buyers trust the nursery. Grows with full deliveries and filled wish lists, shrinks with short deliveries, never below zero.</summary>
    public sealed class Reputation
    {
        public int Value { get; private set; }

        /// <summary>Raised after Value changes, with the new value.</summary>
        public event Action<int> Changed;

        public void Change(int delta)
        {
            var newValue = Math.Max(0, Value + delta);
            if (newValue == Value)
                return;

            Value = newValue;
            Changed?.Invoke(Value);
        }
    }
}
