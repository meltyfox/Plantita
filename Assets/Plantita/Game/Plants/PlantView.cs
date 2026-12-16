using Plantita.Game.Timing;
using Plantita.Sim.Plants;
using UnityEngine;

namespace Plantita.Game.Plants
{
    /// <summary>
    /// Spawns a plant into the sim and shows the visual for its current stage.
    /// Reacts to the sim's StageChanged event instead of polling, so it does no work on frames where nothing changed.
    /// </summary>
    public sealed class PlantView : MonoBehaviour
    {
        [SerializeField] private SimRunner runner;
        [SerializeField] private SpeciesDefinition species;

        public Plant Plant { get; private set; }
        public GameObject CurrentVisual { get; private set; }

        private void Start()
        {
            Plant = runner.Simulation.SpawnPlant(species);
            Plant.StageChanged += OnStageChanged;
            ShowVisualFor(Plant.Stage);
        }

        private void OnDestroy()
        {
            if (Plant == null)
                return;

            Plant.StageChanged -= OnStageChanged;
            if (runner != null && runner.Simulation != null)
                runner.Simulation.RemovePlant(Plant);
        }

        private void OnStageChanged(Plant plant) => ShowVisualFor(plant.Stage);

        private void ShowVisualFor(GrowthStage stage)
        {
            if (CurrentVisual != null)
                Destroy(CurrentVisual);

            var prefab = species.GetVisualPrefab(stage);
            CurrentVisual = prefab != null ? Instantiate(prefab, transform) : null;
        }
    }
}
