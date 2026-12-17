using System;
using System.Collections.Generic;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// Which stock the supplier will sell. Young plants and mature plants of a species unlock once the player has grown
    /// that species to that stage in any tray, so buying ahead is earned by growing. A species with no seed stage sells
    /// young plants from the start, because there is nothing earlier to grow them from.
    /// </summary>
    public sealed class StockUnlocks
    {
        private readonly HashSet<(ISpeciesDefinition species, GrowthStage stage)> grown = new HashSet<(ISpeciesDefinition, GrowthStage)>();

        /// <summary>Raised when a species reaches a stage for the first time.</summary>
        public event Action<ISpeciesDefinition, GrowthStage> Grown;

        public bool HasGrown(ISpeciesDefinition species, GrowthStage stage) => grown.Contains((species, stage));

        /// <summary>Records that a tray of this species reached this stage, and every stage before it.</summary>
        public void RecordGrown(ISpeciesDefinition species, GrowthStage stage)
        {
            if (species == null)
                return;

            for (var reached = GrowthStage.Propagating; reached <= stage; reached++)
                if (grown.Add((species, reached)))
                    Grown?.Invoke(species, reached);
        }

        /// <summary>Whether the supplier sells this kind of stock of this species yet. Says nothing about price or whether the species can be grown that way.</summary>
        public bool IsUnlocked(ISpeciesDefinition species, StockKind kind) => kind switch
        {
            StockKind.Plug => !species.CanPropagateFrom(PropagationSource.Seed) || HasGrown(species, GrowthStage.Liner),
            StockKind.MotherPlant => HasGrown(species, GrowthStage.Finished),
            _ => true,
        };

        /// <summary>The stage the player must grow a species to before this kind of stock unlocks.</summary>
        public static GrowthStage StageNeededFor(StockKind kind) =>
            kind == StockKind.MotherPlant ? GrowthStage.Finished : GrowthStage.Liner;
    }
}
