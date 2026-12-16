using System.Collections.Generic;
using Plantita.Game.Timing;
using Plantita.Sim.Greenhouse;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Builds the sim's greenhouse grid and lays out one plot prefab per cell. Rows run front to back,
    /// and each row's prefab decides that row's light, so the layout is edited by swapping prefabs, not code.
    /// </summary>
    // After SimRunner (-100), which owns the Simulation the grid is built on, and before NurseryRunner (-80), which wraps the grid.
    [DefaultExecutionOrder(-90)]
    public sealed class GreenhouseView : MonoBehaviour
    {
        [SerializeField] private SimRunner runner;

        [Tooltip("Plots across each row.")]
        [Min(1)]
        [SerializeField] private int width = 4;

        [Tooltip("One prefab per row, front to back. The row count is the length of this list.")]
        [SerializeField] private PlotView[] rowPrefabs;

        [Tooltip("World distance between plot centres.")]
        [SerializeField] private Vector2 spacing = new Vector2(1.4f, 1.6f);

        private readonly Dictionary<PlotCoord, PlotView> viewsByCoord = new Dictionary<PlotCoord, PlotView>();

        public GreenhouseGrid Grid { get; private set; }
        public IEnumerable<PlotView> PlotViews => viewsByCoord.Values;

        public PlotView GetPlotView(PlotCoord coord) => viewsByCoord.TryGetValue(coord, out var view) ? view : null;

        private void Awake()
        {
            Grid = new GreenhouseGrid(runner.Simulation, width, rowPrefabs.Length);
            SpawnPlotViews();

            Grid.PlotContentsChanged += OnPlotContentsChanged;
            Grid.Watered += OnWatered;
            runner.Simulation.Clock.Ticked += OnTicked;
        }

        private void OnDestroy()
        {
            if (Grid != null)
            {
                Grid.PlotContentsChanged -= OnPlotContentsChanged;
                Grid.Watered -= OnWatered;
            }
            if (runner != null && runner.Simulation != null)
                runner.Simulation.Clock.Ticked -= OnTicked;
        }

        private void SpawnPlotViews()
        {
            // Centre the grid on this transform so moving the GameObject moves the whole greenhouse.
            var origin = new Vector3(-(width - 1) * spacing.x / 2, 0, -(Grid.Depth - 1) * spacing.y / 2);

            foreach (var plot in Grid.Plots)
            {
                var prefab = rowPrefabs[plot.Coord.Z];
                var localPosition = origin + new Vector3(plot.Coord.X * spacing.x, 0, plot.Coord.Z * spacing.y);
                var view = Instantiate(prefab, transform);
                view.transform.localPosition = localPosition;
                view.name = $"Plot {plot.Coord}";

                plot.LightLevel = view.LightLevel;
                view.Bind(plot);
                viewsByCoord.Add(plot.Coord, view);
            }
        }

        private void OnPlotContentsChanged(Plot plot) => GetPlotView(plot.Coord).ShowPlant(plot.Plant);

        private void OnWatered(Plot plot) => GetPlotView(plot.Coord).RefreshSoil();

        private void OnTicked(long tick)
        {
            foreach (var view in viewsByCoord.Values)
                view.RefreshSoil();
        }
    }
}
