using System.Collections.Generic;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Lays out one slot prefab per bench slot of the Nursery's glasshouse. Rows run front to back, and each row's
    /// prefab decides that row's light, so the layout is edited by swapping prefabs, not code.
    /// </summary>
    public sealed class GreenhouseView : MonoBehaviour
    {
        [Tooltip("Slots across each row.")]
        [Min(1)]
        [SerializeField] private int width = 4;

        [Tooltip("One prefab per row, front to back. The row count is the length of this list.")]
        [SerializeField] private BenchSlotView[] rowPrefabs;

        [Tooltip("World distance between slot centres.")]
        [SerializeField] private Vector2 spacing = new Vector2(1.4f, 1.6f);

        private readonly Dictionary<SlotCoord, BenchSlotView> viewsByCoord = new Dictionary<SlotCoord, BenchSlotView>();
        private Simulation simulation;

        public int Width => width;
        public int Depth => rowPrefabs.Length;
        public Nursery Nursery { get; private set; }
        public Glasshouse Glasshouse => Nursery?.Glasshouse;
        public IEnumerable<BenchSlotView> SlotViews => viewsByCoord.Values;

        public BenchSlotView GetSlotView(SlotCoord coord) => viewsByCoord.TryGetValue(coord, out var view) ? view : null;

        /// <summary>Called once by NurseryRunner after it builds the Nursery.</summary>
        public void Bind(Nursery nursery, Simulation sim)
        {
            Nursery = nursery;
            simulation = sim;
            SpawnSlotViews();

            Glasshouse.SlotContentsChanged += OnSlotContentsChanged;
            Glasshouse.Watered += OnWatered;
            Glasshouse.SlotOwnershipChanged += OnSlotOwnershipChanged;
            simulation.Clock.Ticked += OnTicked;
        }

        private void OnDestroy()
        {
            if (Glasshouse != null)
            {
                Glasshouse.SlotContentsChanged -= OnSlotContentsChanged;
                Glasshouse.Watered -= OnWatered;
                Glasshouse.SlotOwnershipChanged -= OnSlotOwnershipChanged;
            }
            if (simulation != null)
                simulation.Clock.Ticked -= OnTicked;
        }

        private void SpawnSlotViews()
        {
            // Centre the benches on this transform so moving the GameObject moves the whole glasshouse.
            var origin = new Vector3(-(width - 1) * spacing.x / 2, 0, -(Depth - 1) * spacing.y / 2);

            foreach (var slot in Glasshouse.Slots)
            {
                var prefab = rowPrefabs[slot.Coord.Z];
                var view = Instantiate(prefab, transform);
                view.transform.localPosition = origin + new Vector3(slot.Coord.X * spacing.x, 0, slot.Coord.Z * spacing.y);
                view.name = $"Slot {slot.Coord}";
                view.Bind(slot);
                viewsByCoord.Add(slot.Coord, view);
            }
        }

        private void OnSlotContentsChanged(BenchSlot slot) => GetSlotView(slot.Coord).ShowContents();

        private void OnWatered(BenchSlot slot) => GetSlotView(slot.Coord).RefreshSoil();

        private void OnSlotOwnershipChanged(BenchSlot slot) => GetSlotView(slot.Coord).ShowOwnership();

        private void OnTicked(long tick)
        {
            foreach (var view in viewsByCoord.Values)
                view.RefreshSoil();
        }
    }
}
