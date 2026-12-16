using Plantita.Game.Plants;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// One bed in the scene. Its prefab carries the plot's light level, so a shaded bed is a prefab variant
    /// with a canopy and a lower value rather than a separate setting somewhere else.
    /// Shows the current plant's stage model and dries the soil when the plant is thirsty.
    /// </summary>
    public sealed class PlotView : MonoBehaviour
    {
        [Tooltip("0 (dark) to 1 (full sun). Copied into the sim plot when the greenhouse is built.")]
        [Range(0, 1)]
        [SerializeField] private float lightLevel = 1;

        [SerializeField] private Renderer soilRenderer;
        [SerializeField] private Material wetSoil;
        [SerializeField] private Material drySoil;

        [Tooltip("Plant models are spawned as children of this point on the soil surface.")]
        [SerializeField] private Transform plantAnchor;

        private Plant boundPlant;

        public float LightLevel => lightLevel;
        public Plot Plot { get; private set; }
        public GameObject CurrentVisual { get; private set; }
        public bool ShowsDrySoil { get; private set; }

        public void Bind(Plot plot)
        {
            Plot = plot;
            ShowPlant(plot.Plant);
        }

        /// <summary>Called when the plot gains or loses a plant.</summary>
        public void ShowPlant(Plant plant)
        {
            if (boundPlant != null)
                boundPlant.StageChanged -= OnStageChanged;

            boundPlant = plant;
            if (boundPlant != null)
                boundPlant.StageChanged += OnStageChanged;

            ShowVisualForCurrentStage();
            RefreshSoil();
        }

        /// <summary>Called once per sim tick, since that is the only time water levels change.</summary>
        public void RefreshSoil()
        {
            // Dry means "thirst is slowing growth" for this species, so the cue lines up with the sim
            // instead of a separate threshold that could disagree with it.
            var isDry = boundPlant == null ||
                        boundPlant.Species.GetWaterSatisfaction(boundPlant.WaterLevel) < 1;

            ShowsDrySoil = isDry;
            var wanted = isDry ? drySoil : wetSoil;
            if (soilRenderer.sharedMaterial == wanted)
                return;

            // Swapping between two shared materials rather than tinting with a MaterialPropertyBlock keeps the soil
            // compatible with the SRP Batcher.
            soilRenderer.sharedMaterial = wanted;
        }

        private void OnDestroy()
        {
            if (boundPlant != null)
                boundPlant.StageChanged -= OnStageChanged;
        }

        private void OnStageChanged(Plant plant) => ShowVisualForCurrentStage();

        private void ShowVisualForCurrentStage()
        {
            if (CurrentVisual != null)
                Destroy(CurrentVisual);

            CurrentVisual = null;
            if (boundPlant == null)
                return;

            // The sim only knows the interface; visuals live on the Unity-side asset.
            var prefab = (boundPlant.Species as SpeciesDefinition)?.GetVisualPrefab(boundPlant.Stage);
            if (prefab != null)
                CurrentVisual = Instantiate(prefab, plantAnchor, worldPositionStays: false);
        }
    }
}
