using Plantita.Game.Plants;
using UnityEngine;

namespace Plantita.Game.Timing
{
    /// <summary>
    /// Temporary on-screen readout of clock and plant state for the sandbox scene.
    /// Uses IMGUI because it is throwaway; the real HUD is built in UI Toolkit in M3.
    /// </summary>
    public sealed class SimStatusReadout : MonoBehaviour
    {
        [SerializeField] private SimRunner runner;
        [SerializeField] private PlantView plantView;

        private void OnGUI()
        {
            if (runner == null || runner.Simulation == null)
                return;

            var clock = runner.Simulation.Clock;
            var text = $"Tick {clock.TickCount}  ({clock.ElapsedSimSeconds:0.00} sim s)\n" +
                       $"Speed: {clock.Speed}   [Space] pause  [1] normal  [3] fast";

            var plant = plantView != null ? plantView.Plant : null;
            if (plant != null)
                text += $"\n{plant.Species.DisplayName}: {plant.Stage} ({plant.StageProgress:P0})";

            GUI.Label(new Rect(12, 12, 600, 80), text);
        }
    }
}
