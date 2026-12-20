using System;
using System.Collections.Generic;
using Plantita.Game.Hud;
using Plantita.Sim.Upgrades;
using UnityEngine;

namespace Plantita.Game.Upgrades
{
    /// <summary>
    /// One upgrade on sale in Buy → Equipment, tunable in the Inspector during Play. Money is pence. The modifiers say
    /// what it does; see UpgradeEffect for what each one's value means.
    /// </summary>
    [CreateAssetMenu(fileName = "Upgrade", menuName = "Plantita/Upgrade")]
    public sealed class UpgradeDefinition : ScriptableObject, IUpgradeDefinition
    {
        [Serializable]
        private struct ModifierEntry
        {
            public UpgradeEffect effect;
            public float value;
        }

        [Tooltip("Stable key for saves and tier requirements. Never change it once used.")]
        [SerializeField] private string id = "new-upgrade";

        [SerializeField] private string displayName = "New Upgrade";

        [Tooltip("One line for the Equipment card: what it does.")]
        [TextArea] [SerializeField] private string description;

        [Tooltip("Heading it's listed under in the Equipment tab.")]
        [SerializeField] private string category = "Glasshouse";

        [SerializeField] private Glyph icon = Glyph.ForkAndTrowel;

        [Tooltip("Pence to buy, or to fit to one bench.")]
        [SerializeField, Min(0)] private int price = 10000;

        [Tooltip("Pence charged every week while owned, such as wages. Zero for most.")]
        [SerializeField, Min(0)] private int weeklyCost;

        [Tooltip("kWh each owned slot it covers uses a day while working.")]
        [SerializeField, Min(0)] private float energyPerSlotPerDay;

        [Tooltip("Nursery tier needed before it's on sale.")]
        [SerializeField, Min(1)] private int tier = 1;

        [SerializeField] private UpgradeScope scope = UpgradeScope.Nursery;

        [SerializeField] private ModifierEntry[] modifiers = Array.Empty<ModifierEntry>();

        private List<UpgradeModifier> cachedModifiers;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public string Category => category;
        public Glyph Icon => icon;
        public int Price => price;
        public int WeeklyCost => weeklyCost;
        public double EnergyPerSlotPerDay => energyPerSlotPerDay;
        public int Tier => tier;
        public UpgradeScope Scope => scope;

        // Cached because the sim reads it for every slot every tick; OnValidate rebuilds it when edited during Play.
        public IReadOnlyList<UpgradeModifier> Modifiers => cachedModifiers ??= BuildModifiers();

        private List<UpgradeModifier> BuildModifiers()
        {
            var list = new List<UpgradeModifier>();
            if (modifiers != null)
                foreach (var entry in modifiers)
                    list.Add(new UpgradeModifier(entry.effect, entry.value));
            return list;
        }

        private void OnValidate() => cachedModifiers = null;
    }
}
