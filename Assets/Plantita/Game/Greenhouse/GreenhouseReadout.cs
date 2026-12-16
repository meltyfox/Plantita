using Plantita.Game.Timing;
using Plantita.Sim.Greenhouse;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Temporary text readout of the clock, the hovered plot and the last action, until the
    /// UI Toolkit HUD and plant inspector in M3. IMGUI because it is throwaway.
    /// </summary>
    public sealed class GreenhouseReadout : MonoBehaviour
    {
        private const float ReferenceHeight = 720;

        [SerializeField] private SimRunner runner;
        [SerializeField] private GreenhouseView greenhouse;
        [SerializeField] private PlotInteraction interaction;

        private string lastActionText = "";

        // Start rather than OnEnable: the grid is created in GreenhouseView.Awake, and Awake order between objects isn't fixed.
        private void Start()
        {
            greenhouse.Grid.Harvested += OnHarvested;
            interaction.Tended += OnTended;
        }

        private void OnDestroy()
        {
            if (greenhouse != null && greenhouse.Grid != null)
                greenhouse.Grid.Harvested -= OnHarvested;
            if (interaction != null)
                interaction.Tended -= OnTended;
        }

        // Harvested fires inside Tend, before Tended, so a harvest's text is written here and not overwritten below.
        private void OnHarvested(Plot plot, Harvest harvest) =>
            lastActionText = $"Harvested {harvest.Species.DisplayName}: {Stars(harvest.QualityStars)}";

        private void OnTended(PlotView plotView, PlotActionResult result)
        {
            if (result != PlotActionResult.Harvested)
                lastActionText = result.ToString();
        }

        private void OnGUI()
        {
            if (runner == null || runner.Simulation == null)
                return;

            GUI.matrix = Matrix4x4.Scale(Vector3.one * (Screen.height / ReferenceHeight));

            var clock = runner.Simulation.Clock;
            var text = $"{clock.ElapsedSimSeconds:0} sim s   Speed: {clock.Speed}   [Space] pause  [1] normal  [3] fast\n" +
                       "Tap a bed: plant, then water, then harvest when grown";

            var plotView = interaction != null ? interaction.HoveredPlot : null;
            if (plotView != null)
                text += "\n\n" + DescribePlot(plotView.Plot);

            if (lastActionText.Length > 0)
                text += $"\n\nLast action: {lastActionText}";

            GUI.Label(new Rect(12, 12, 700, 220), text);
        }

        private static string DescribePlot(Plot plot)
        {
            var header = $"Bed {plot.Coord}   light {plot.LightLevel:P0}";
            var plant = plot.Plant;
            if (plant == null)
                return header + "\nEmpty";

            return header +
                   $"\n{plant.Species.DisplayName}: {plant.Stage} ({plant.StageProgress:P0})" +
                   $"\nWater {plant.WaterLevel:P0}   Happiness {plant.Satisfaction:P0}" +
                   $"\nQuality so far: {Stars(plant.QualityStars)}";
        }

        private static string Stars(int count) => new string('*', count);
    }
}
