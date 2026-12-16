using Plantita.Game.Greenhouse;
using Plantita.Game.Plants;
using Plantita.Game.Timing;
using Plantita.Sim;
using UnityEngine;

namespace Plantita.Game.Economy
{
    /// <summary>Builds the sim's Nursery (money, orders, shop, days) on top of the scene's greenhouse.</summary>
    [DefaultExecutionOrder(-80)]
    public sealed class NurseryRunner : MonoBehaviour
    {
        [SerializeField] private SimRunner runner;
        [SerializeField] private GreenhouseView greenhouse;
        [SerializeField] private EconomySettings settings;

        [Tooltip("Every species the shop sells, in seed tray order.")]
        [SerializeField] private SpeciesDefinition[] catalogue;

        [Tooltip("Seeds the order stream: the same seed gives the same orders, which makes play sessions repeatable.")]
        [SerializeField] private int orderSeed = 2026;

        public Nursery Nursery { get; private set; }
        public SpeciesDefinition[] Catalogue => catalogue;

        private void Awake()
        {
            Nursery = new Nursery(runner.Simulation, greenhouse.Grid, settings, catalogue, orderSeed);
        }
    }
}
