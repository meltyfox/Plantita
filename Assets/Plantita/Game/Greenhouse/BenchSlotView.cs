using Plantita.Game.Plants;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// One bench slot in the scene. Its prefab carries the slot's share of daylight, so a shaded slot is a prefab variant
    /// with a canopy and a lower value rather than a setting somewhere else. Shows the stage model of the tray or mother
    /// plant in it with one plant model per plant in the tray, and dries the compost when it's thirsty. A slot the nursery
    /// hasn't bought yet shows as a bare, greyed frame.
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

        [Tooltip("Loop around the tray's base, shown while something is dragged over the slot to say if it can be dropped.")]
        [SerializeField] private LineRenderer dropOutline;

        [Tooltip("The tray frame's sides, greyed out while the nursery doesn't own the slot.")]
        [SerializeField] private Renderer[] frameRenderers;
        [SerializeField] private Material unownedFrame;

        private Material[] ownedFrameMaterials;

        private Tray boundTray;
        private MotherPlant boundMother;

        public float LightLevel => lightLevel;
        public BenchSlot Slot { get; private set; }
        public GameObject CurrentVisual { get; private set; }
        public bool ShowsDrySoil { get; private set; }
        public bool ShowsDropOutline => dropOutline != null && dropOutline.enabled;
        public Color DropOutlineColor => dropOutline != null ? dropOutline.startColor : Color.clear;
        public bool ShowsOwned { get; private set; } = true;

        public void Bind(BenchSlot slot)
        {
            Slot = slot;
            slot.LightFactor = lightLevel;
            ShowContents();
            ShowOwnership();
        }

        /// <summary>Called when the slot is bought: an unowned slot has no compost and a greyed frame.</summary>
        public void ShowOwnership()
        {
            var owned = Slot == null || Slot.IsOwned;
            ShowsOwned = owned;
            soilRenderer.enabled = owned;

            if (frameRenderers == null || unownedFrame == null)
                return;

            if (ownedFrameMaterials == null)
            {
                ownedFrameMaterials = new Material[frameRenderers.Length];
                for (var i = 0; i < frameRenderers.Length; i++)
                    ownedFrameMaterials[i] = frameRenderers[i].sharedMaterial;
            }

            for (var i = 0; i < frameRenderers.Length; i++)
                frameRenderers[i].sharedMaterial = owned ? ownedFrameMaterials[i] : unownedFrame;
        }

        /// <summary>Called when the slot gains, loses or changes what it holds.</summary>
        public void ShowContents()
        {
            Unbind();
            boundTray = Slot.Tray;
            boundMother = Slot.Mother;
            if (boundTray != null)
            {
                boundTray.StageChanged += OnStageChanged;
                boundTray.CountChanged += OnCountChanged;
            }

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

        /// <summary>Outlines the tray base in a colour that says whether the dragged action or item can be dropped here.</summary>
        public void ShowDropOutline(Color color)
        {
            if (dropOutline == null)
                return;

            // The outline material uses vertex colour, so tinting is a property change, not a new material.
            dropOutline.startColor = color;
            dropOutline.endColor = color;
            dropOutline.enabled = true;
        }

        public void HideDropOutline()
        {
            if (dropOutline != null)
                dropOutline.enabled = false;
        }

        /// <summary>
        /// Shows the first count plants of a stage model and hides the rest. Stage models hold one child per plant at a
        /// full tray, so seed that didn't come up or plants already sold leave visible gaps.
        /// </summary>
        public static void ShowPlantCount(Transform stageModel, int count)
        {
            for (var i = 0; i < stageModel.childCount; i++)
                stageModel.GetChild(i).gameObject.SetActive(i < count);
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (boundTray == null)
                return;

            boundTray.StageChanged -= OnStageChanged;
            boundTray.CountChanged -= OnCountChanged;
        }

        private void OnStageChanged(Tray tray) => ShowVisualForCurrentStage();

        private void OnCountChanged(Tray tray)
        {
            if (CurrentVisual != null)
                ShowPlantCount(CurrentVisual.transform, tray.Count);
        }

        private void ShowVisualForCurrentStage()
        {
            if (CurrentVisual != null)
                Destroy(CurrentVisual);

            CurrentVisual = null;

            // The sim only knows the interface; visuals live on the Unity-side asset.
            var species = (boundTray?.Species ?? boundMother?.Species) as SpeciesDefinition;
            GameObject prefab = null;
            if (species != null)
                prefab = boundTray != null ? species.GetVisualPrefab(boundTray.Stage) : species.MotherPlantVisual;
            if (prefab != null)
                CurrentVisual = Instantiate(prefab, plantAnchor, worldPositionStays: false);
            if (CurrentVisual != null && boundTray != null)
                ShowPlantCount(CurrentVisual.transform, boundTray.Count);
        }
    }
}
