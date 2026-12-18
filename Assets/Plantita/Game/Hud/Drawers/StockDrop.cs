using Plantita.Game.Hud.Drag;
using Plantita.Game.Plants;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Game.Hud.Drawers
{
    /// <summary>A Buy drawer card dragged onto an empty slot: pays for and places seed, young plants or a mature plant.</summary>
    public sealed class StockDrop : ITrayDrop
    {
        private readonly Nursery nursery;

        public StockDrop(SpeciesDefinition species, StockKind kind, Nursery nursery)
        {
            Species = species;
            Kind = kind;
            this.nursery = nursery;
        }

        public SpeciesDefinition Species { get; }
        public StockKind Kind { get; }
        public StockChoice Choice => new StockChoice(Species, Kind);

        public Glyph Glyph => GlyphFor(Kind);
        public string ColorClass => "glyph--leaf";

        public static Glyph GlyphFor(StockKind kind) => kind == StockKind.Seed ? Glyph.SeedPacket : Glyph.PottedPlant;

        /// <summary>
        /// What starting a slot of this species from this kind of stock costs, or -1 if it can't be started that way.
        /// Seed fills a propagation tray; young plants arrive as a full young tray.
        /// </summary>
        public static int CostFor(ISpeciesDefinition species, StockKind kind) => kind switch
        {
            StockKind.MotherPlant => species.CanPropagateFrom(PropagationSource.Cutting) ? Pricing.MotherPlantCost(species) : -1,
            StockKind.Seed => species.CanPropagateFrom(PropagationSource.Seed)
                ? Pricing.TrayStockCost(species, PropagationSource.Seed, species.GetPlantsPerSlot(GrowthStage.Propagating))
                : -1,
            StockKind.Plug => species.CanPropagateFrom(PropagationSource.Plug)
                ? Pricing.TrayStockCost(species, PropagationSource.Plug, species.GetPlantsPerSlot(GrowthStage.Liner))
                : -1,
            _ => -1,
        };

        public bool CanDropOn(BenchSlot target)
        {
            var cost = CostFor(Species, Kind);
            return target.IsFree && cost >= 0 && nursery.Supplier.IsUnlocked(Species, Kind) && nursery.Wallet.Money >= cost;
        }

        public SlotActionResult DropOn(BenchSlot target) => Kind == StockKind.MotherPlant
            ? nursery.Glasshouse.TryPlaceMotherPlant(target.Coord, Species)
            : nursery.Glasshouse.TryStartTray(target.Coord, Species, StockChoice.ToSource(Kind));
    }
}
