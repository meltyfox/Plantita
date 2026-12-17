using Plantita.Game.Plants;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// One bench slot in the scene. Its prefab carries the slot's share of daylight, so a shaded slot is a prefab variant
    /// with a canopy and a lower value rather than a setting somewhere else. Shows the stage model of the tray or mother
    /// plant in it, and dries the compost when it's thirsty.
    /// </summary>
    public sealed class BenchSlotView : MonoBehaviour
    {
        [Tooltip("0 (dark) to 1 (full daylight). Copied into the sim slot when the greenhouse is built.")]
        [Range(0, 1)]
        [SerializeField] private float lightLevel = 1;

        [SerializeField] private Renderer soilRenderer;
        [SerializeField] private Material wetSoil;
        [SerializeField] private Material drySoil;

        [Tooltip("Plant models are spawned as children of this point on the compost surface.")]
        [SerializeField] private Transform plantAnchor;

        private Tray boundTray;
        private MotherPlant boundMother;

        public float LightLevel => lightLevel;
        public BenchSlot Slot { get; private set; }
        public GameObject CurrentVisual { get; private set; }
        public bool ShowsDrySoil { get; private set; }

        public void Bind(BenchSlot slot)
        {
            Slot = slot;
            slot.LightFactor = lightLevel;
            ShowContents();
        }

        /// <summary>Called when the slot gains, loses or changes what it holds.</summary>
        public void ShowContents()
        {
            if (boundTray != null)
                boundTray.StageChanged -= OnStageChanged;

            boundTray = Slot.Tray;
            boundMother = Slot.Mother;
            if (boundTray != null)
                boundTray.StageChanged += OnStageChanged;

            ShowVisualForCurrentStage();
            RefreshSoil();
        }

        /// <summary>Called once per sim tick, since that is the only time water levels change.</summary>
        public void RefreshSoil()
        {
            // Dry means "thirst is slowing growth" for this species, so the cue lines up with the sim
            // instead of a separate threshold that could disagree with it.
            var needs = Slot?.Needs;
            var isDry = needs == null || needs.IsDry;

            ShowsDrySoil = isDry;
            var wanted = isDry ? drySoil : wetSoil;
            if (soilRenderer.sharedMaterial == wanted)
                return;

            // Swapping between two shared materials rather than tinting with a MaterialPropertyBlock keeps the compost
            // compatible with the SRP Batcher.
            soilRenderer.sharedMaterial = wanted;
        }

        private void OnDestroy()
        {
            if (boundTray != null)
                boundTray.StageChanged -= OnStageChanged;
        }

        private void OnStageChanged(Tray tray) => ShowVisualForCurrentStage();

        private void ShowVisualForCurrentStage()
        {
            if (CurrentVisual != null)
                Destroy(CurrentVisual);

            CurrentVisual = null;

            // The sim only knows the interface; visuals live on the Unity-side asset. A mother plant shows as a finished plant.
            var species = (boundTray?.Species ?? boundMother?.Species) as SpeciesDefinition;
            var stage = boundTray?.Stage ?? GrowthStage.Finished;
            var prefab = species != null ? species.GetVisualPrefab(stage) : null;
            if (prefab != null)
                CurrentVisual = Instantiate(prefab, plantAnchor, worldPositionStays: false);
        }
    }
}
