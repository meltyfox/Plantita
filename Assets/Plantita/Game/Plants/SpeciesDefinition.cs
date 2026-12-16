using System;
using Plantita.Sim.Plants;
using UnityEngine;

namespace Plantita.Game.Plants
{
    /// <summary>
    /// Designer-editable species data. Implements the sim's interface directly rather than being
    /// copied into the sim, so tuning a value in the Inspector during Play changes growth live.
    /// </summary>
    [CreateAssetMenu(fileName = "Species", menuName = "Plantita/Species Definition")]
    public sealed class SpeciesDefinition : ScriptableObject, ISpeciesDefinition
    {
        [Serializable]
        public struct StageSettings
        {
            [Tooltip("Sim seconds spent in this stage before moving to the next, with all needs met. Ignored for the final stage.")]
            [Min(0)] public float seconds;

            [Tooltip("Shown while the plant is in this stage.")]
            public GameObject visualPrefab;
        }

        [SerializeField] private string displayName = "New Species";

        [Tooltip("One entry per growth stage, in order: Seed, Sprout, Young, Mature.")]
        [SerializeField] private StageSettings[] stages = new StageSettings[GrowthStages.Count];

        [Header("Needs")]
        [Tooltip("Fraction of a full water reservoir used per sim second. 0.02 runs dry in 50 sim seconds.")]
        [Range(0, 0.2f)]
        [SerializeField] private float waterDrainPerSecond = 0.02f;

        [Tooltip("X: water level (0 dry, 1 just watered). Y: satisfaction 0 to 1. Growth speed and quality follow the weaker of water and light.")]
        [SerializeField] private AnimationCurve waterSatisfaction = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(0.3f, 1), new Keyframe(1, 1));

        [Tooltip("X: plot light level (0 dark, 1 full sun). Y: satisfaction 0 to 1.")]
        [SerializeField] private AnimationCurve lightSatisfaction = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(0.6f, 1), new Keyframe(1, 1));

        [Header("Economy")]
        [Tooltip("Money paid each time one is planted.")]
        [Min(0)] [SerializeField] private int seedCost = 5;

        [Tooltip("What a one-star harvest sells for when no order wants it. Order rewards scale from this too.")]
        [Min(0)] [SerializeField] private int sellPrice = 10;

        [Tooltip("One-off shop price to start growing this species. Ignored when Unlocked At Start is on.")]
        [Min(0)] [SerializeField] private int unlockCost = 50;

        [SerializeField] private bool unlockedAtStart = true;

        [Header("UI")]
        [Tooltip("Shown on seed buttons, orders and the inspector. Made by Plantita > Content > Render Species Icons.")]
        [SerializeField] private Texture2D icon;

        [Tooltip("What the icon renderer photographs. Leave empty to use the Mature stage; set it when a harvested model reads better small.")]
        [SerializeField] private GameObject iconModel;

        public string DisplayName => displayName;

        public Texture2D Icon
        {
            get => icon;
            set => icon = value;
        }

        public GameObject IconModel => iconModel;

        public int SeedCost => seedCost;
        public int SellPrice => sellPrice;
        public int UnlockCost => unlockCost;
        public bool UnlockedAtStart => unlockedAtStart;

        public double GetSecondsInStage(GrowthStage stage) => stages[(int)stage].seconds;

        public GameObject GetVisualPrefab(GrowthStage stage) => stages[(int)stage].visualPrefab;

        public double WaterDrainPerSecond => waterDrainPerSecond;

        public double GetWaterSatisfaction(double waterLevel) => waterSatisfaction.Evaluate((float)waterLevel);

        public double GetLightSatisfaction(double lightLevel) => lightSatisfaction.Evaluate((float)lightLevel);

        // The array is indexed by stage, so it must always have exactly one entry per stage
        // even if someone resizes it in the Inspector.
        private void OnValidate()
        {
            if (stages == null || stages.Length != GrowthStages.Count)
                Array.Resize(ref stages, GrowthStages.Count);
        }
    }
}
