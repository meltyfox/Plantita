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
            [Tooltip("Sim seconds spent in this stage before moving to the next. Ignored for the final stage.")]
            [Min(0)] public float seconds;

            [Tooltip("Shown while the plant is in this stage.")]
            public GameObject visualPrefab;
        }

        [SerializeField] private string displayName = "New Species";

        [Tooltip("One entry per growth stage, in order: Seed, Sprout, Young, Mature.")]
        [SerializeField] private StageSettings[] stages = new StageSettings[GrowthStages.Count];

        public string DisplayName => displayName;

        public double GetSecondsInStage(GrowthStage stage) => stages[(int)stage].seconds;

        public GameObject GetVisualPrefab(GrowthStage stage) => stages[(int)stage].visualPrefab;

        // The array is indexed by stage, so it must always have exactly one entry per stage
        // even if someone resizes it in the Inspector.
        private void OnValidate()
        {
            if (stages == null || stages.Length != GrowthStages.Count)
                Array.Resize(ref stages, GrowthStages.Count);
        }
    }
}
