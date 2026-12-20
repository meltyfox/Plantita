using Plantita.Game.Climate;
using Plantita.Game.Events;
using Plantita.Game.Greenhouse;
using Plantita.Game.Plants;
using Plantita.Game.Progression;
using Plantita.Game.Timing;
using Plantita.Game.Upgrades;
using Plantita.Sim;
using UnityEngine;

namespace Plantita.Game.Economy
{
    /// <summary>Builds the sim's Nursery on the scene's clock, sized to the scene's benches, and hands it to the greenhouse view.</summary>
    // After SimRunner (-100), which owns the clock, and before GreenhouseView and the HUD, which read the Nursery.
    [DefaultExecutionOrder(-90)]
    public sealed class NurseryRunner : MonoBehaviour
    {
        [SerializeField] private SimRunner runner;
        [SerializeField] private GreenhouseView greenhouse;
        [SerializeField] private EconomySettings settings;
        [SerializeField] private ClimateSettings climate;

        [Tooltip("Every species the supplier sells, in stock tray order.")]
        [SerializeField] private SpeciesDefinition[] catalogue;

        [Tooltip("Every upgrade on sale in Buy → Equipment, in display order within each category.")]
        [SerializeField] private UpgradeDefinition[] upgrades;

        [Tooltip("The nursery tiers, from Hobby Grower up. Leave empty to play with nothing gated.")]
        [SerializeField] private TierDefinition[] tiers;

        [Tooltip("The events the director can put in the alert stack.")]
        [SerializeField] private EventDefinition[] events;

        [Tooltip("Seeds every random stream (weather, orders, germination), so a seed gives a repeatable game.")]
        [SerializeField] private int seed = 2026;

        public Nursery Nursery { get; private set; }
        public SpeciesDefinition[] Catalogue => catalogue;
        public EconomySettings Settings => settings;
        public UpgradeDefinition[] Upgrades => upgrades;
        public TierDefinition[] Tiers => tiers;
        public EventDefinition[] Events => events;

        private void Awake()
        {
            Nursery = new Nursery(runner.Simulation, greenhouse.Width, greenhouse.Depth, settings, climate, catalogue, seed, upgrades, tiers, events);
            greenhouse.Bind(Nursery, runner.Simulation);
        }
    }
}
