using System;
using Plantita.Sim.Plants;
using UnityEngine;

namespace Plantita.Game.Plants
{
    /// <summary>
    /// Designer-editable species data. Implements the sim's interface directly rather than being copied into the sim,
    /// so tuning a value in the Inspector during Play changes growth live. Times are game days; money is pence.
    /// </summary>
    [CreateAssetMenu(fileName = "Species", menuName = "Plantita/Species Definition")]
    public sealed class SpeciesDefinition : ScriptableObject, ISpeciesDefinition
    {
        [Serializable]
        public struct StageSettings
        {
            [Tooltip("Game days a tray spends growing in this stage with every need met. Ignored for Overgrown.")]
            [Min(0)] public float days;

            [Tooltip("Shown while a tray is in this stage.")]
            public GameObject visualPrefab;
        }

        [SerializeField] private string displayName = "New Species";

        [Tooltip("Nursery tier (1 to 4) at which the supplier starts selling this species.")]
        [Range(1, 4)]
        [SerializeField] private int tier = 1;

        [Tooltip("One entry per growth stage, in order: Propagating, Liner, Finished, Overgrown.")]
        [SerializeField] private StageSettings[] stages = new StageSettings[GrowthStages.Count];

        // Two sizes rather than one per stage: a tray only changes its count when it's potted on, so rooting and
        // young plants share a size, as do finished and overgrown pots.
        [Header("Tray size")]
        [Tooltip("Plants in one bench slot while rooting and as young plants. A whole multiple of the finished size, so potting on fills trays exactly.")]
        [Min(1)] [SerializeField] private int youngPlantsPerSlot = 8;

        [Tooltip("Plants in one bench slot once finished, and when overgrown.")]
        [Min(1)] [SerializeField] private int finishedPlantsPerSlot = 4;

        [Header("Propagation")]
        [SerializeField] private bool fromPlugs = true;
        [SerializeField] private bool fromSeed = true;

        [Tooltip("Also allows buying a mother plant, which gives free cuttings.")]
        [SerializeField] private bool fromCuttings = true;

        [Tooltip("Extra Propagating days when started from seed.")]
        [Min(0)] [SerializeField] private float germinationDays = 14;

        [Tooltip("The worst fraction of a seed tray that comes up. Each tray rolls between this and 1.")]
        [Range(0, 1)] [SerializeField] private float minGerminationRate = 0.6f;

        [Header("Needs")]
        [Tooltip("Game days from just watered to bone dry at the climate's normal drying rate.")]
        [Min(0.1f)] [SerializeField] private float waterIntervalDays = 5;

        [Tooltip("X: water level (0 dry, 1 just watered). Y: satisfaction 0 to 1. Growth and quality follow the weakest need.")]
        [SerializeField] private AnimationCurve waterSatisfaction = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(0.3f, 1), new Keyframe(1, 1));

        [Tooltip("X: light reaching the slot (0 dark, 1 full sun). Y: satisfaction 0 to 1.")]
        [SerializeField] private AnimationCurve lightSatisfaction = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(0.6f, 1), new Keyframe(1, 1));

        [Tooltip("°C at or below which the plant stops growing.")]
        [SerializeField] private float chillTemperature = 10;

        [Tooltip("°C range in which temperature doesn't slow growth.")]
        [SerializeField] private Vector2 comfortTemperature = new Vector2(18, 26);

        [Tooltip("°C at or above which the plant stops growing.")]
        [SerializeField] private float heatLimitTemperature = 35;

        [Header("Economy (pence)")]
        [Tooltip("Supermarket price for one 1-star finished plant. Every channel's price is built from this.")]
        [Min(0)] [SerializeField] private int basePrice = 300;

        [Min(0)] [SerializeField] private int plugPrice = 90;

        [Tooltip("Seed for one propagation tray.")]
        [Min(0)] [SerializeField] private int seedTrayPrice = 200;

        [Min(0)] [SerializeField] private int motherPlantPrice = 1500;

        [Tooltip("Pot and compost for each liner potted on.")]
        [Min(0)] [SerializeField] private int pottingOnCostPerPlant = 55;

        [Header("Mother stock")]
        [Min(0)] [SerializeField] private int cuttingsPerHarvest = 12;

        [Tooltip("Game days with every need met for a mother plant to grow a new set of cuttings.")]
        [Min(0.1f)] [SerializeField] private float daysBetweenCuttings = 21;

        [Tooltip("Shown in a slot that holds a mother plant.")]
        [SerializeField] private GameObject motherPlantVisual;

        [Header("UI")]
        [Tooltip("Shown on stock buttons, order cards and the plant status popup. Made by Plantita > Content > Render Species Icons.")]
        [SerializeField] private Texture2D icon;

        [Tooltip("What the icon renderer photographs. Leave empty to use the Finished stage.")]
        [SerializeField] private GameObject iconModel;

        public string DisplayName => displayName;
        public int Tier => tier;

        public Texture2D Icon
        {
            get => icon;
            set => icon = value;
        }

        public GameObject IconModel => iconModel;

        public bool CanPropagateFrom(PropagationSource source) => source switch
        {
            PropagationSource.Plug => fromPlugs,
            PropagationSource.Seed => fromSeed,
            _ => fromCuttings,
        };

        public double GetDaysInStage(GrowthStage stage) => stages[(int)stage].days;
        public double GerminationDays => germinationDays;
        public double MinGerminationRate => minGerminationRate;
        public int GetPlantsPerSlot(GrowthStage stage) =>
            Mathf.Max(1, stage is GrowthStage.Propagating or GrowthStage.Liner ? youngPlantsPerSlot : finishedPlantsPerSlot);
        public GameObject GetVisualPrefab(GrowthStage stage) => stages[(int)stage].visualPrefab;
        public GameObject MotherPlantVisual => motherPlantVisual;

        public double WaterIntervalDays => waterIntervalDays;
        public double GetWaterSatisfaction(double waterLevel) => waterSatisfaction.Evaluate((float)waterLevel);
        public double GetLightSatisfaction(double lightLevel) => lightSatisfaction.Evaluate((float)lightLevel);

        public TemperatureRange Temperature =>
            new TemperatureRange(chillTemperature, comfortTemperature.x, comfortTemperature.y, heatLimitTemperature);

        public int BasePrice => basePrice;
        public int PlugPrice => plugPrice;
        public int SeedTrayPrice => seedTrayPrice;
        public int MotherPlantPrice => motherPlantPrice;
        public int PottingOnCostPerPlant => pottingOnCostPerPlant;
        public int CuttingsPerHarvest => cuttingsPerHarvest;
        public double DaysBetweenCuttings => daysBetweenCuttings;

        private void OnValidate()
        {
            // The array is indexed by stage, so keep exactly one entry per stage even if resized in the Inspector.
            if (stages == null || stages.Length != GrowthStages.Count)
                Array.Resize(ref stages, GrowthStages.Count);

            // TemperatureRange rejects out-of-order values, so keep them ordered as they're edited.
            comfortTemperature.y = Mathf.Max(comfortTemperature.x, comfortTemperature.y);
            chillTemperature = Mathf.Min(chillTemperature, comfortTemperature.x);
            heatLimitTemperature = Mathf.Max(heatLimitTemperature, comfortTemperature.y);
        }
    }
}
