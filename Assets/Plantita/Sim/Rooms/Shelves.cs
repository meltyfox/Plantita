using System;
using System.Collections.Generic;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Rooms
{
    /// <summary>
    /// Ready trays kept off the benches, in the stock room or on the shop's shelves. Plants here don't grow and need no
    /// care, but they keep ageing: a tray past its prime loses stars just as it would on a bench.
    /// </summary>
    public sealed class Shelves
    {
        private readonly List<Tray> trays = new List<Tray>();
        private readonly Func<int> capacity;

        public Shelves(Func<int> capacity)
        {
            this.capacity = capacity ?? throw new ArgumentNullException(nameof(capacity));
        }

        /// <summary>Trays on the shelves, in the order they arrived.</summary>
        public IReadOnlyList<Tray> Trays => trays;

        /// <summary>Trays the shelves can hold.</summary>
        public int Capacity => Math.Max(0, capacity());

        public bool HasRoom => trays.Count < Capacity;

        public int PlantCount
        {
            get
            {
                var count = 0;
                foreach (var tray in trays)
                    count += tray.Count;
                return count;
            }
        }

        /// <summary>Raised after a tray arrives or leaves, or plants are taken from one.</summary>
        public event Action Changed;

        public bool Contains(Tray tray) => trays.Contains(tray);

        internal bool TryAdd(Tray tray)
        {
            if (tray == null || !tray.IsReadyToSell || !HasRoom || trays.Contains(tray))
                return false;
            trays.Add(tray);
            Changed?.Invoke();
            return true;
        }

        internal bool Remove(Tray tray)
        {
            if (!trays.Remove(tray))
                return false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Takes plants from a tray, and the tray itself once it's empty.</summary>
        internal void RemovePlants(Tray tray, int count)
        {
            tray.RemovePlants(count);
            if (tray.Count == 0)
                trays.Remove(tray);
            Changed?.Invoke();
        }

        internal void Clear()
        {
            if (trays.Count == 0)
                return;
            trays.Clear();
            Changed?.Invoke();
        }

        internal void Age(double days)
        {
            foreach (var tray in trays)
                tray.AgeOffBench(days);
        }
    }
}
