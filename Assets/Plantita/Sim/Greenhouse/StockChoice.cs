using Plantita.Sim.Plants;

namespace Plantita.Sim.Greenhouse
{
    public enum StockKind
    {
        Plug,
        Seed,
        Cutting,
        MotherPlant,
    }

    /// <summary>What a tap on an empty slot puts there: a species and where its plants come from.</summary>
    public readonly struct StockChoice
    {
        public StockChoice(ISpeciesDefinition species, StockKind kind)
        {
            Species = species;
            Kind = kind;
        }

        public ISpeciesDefinition Species { get; }
        public StockKind Kind { get; }
        public bool IsNone => Species == null;

        public static StockChoice None => default;

        /// <summary>The propagation source for a tray of this kind. Mother plants aren't trays and have none.</summary>
        public static PropagationSource ToSource(StockKind kind) => kind switch
        {
            StockKind.Plug => PropagationSource.Plug,
            StockKind.Seed => PropagationSource.Seed,
            _ => PropagationSource.Cutting,
        };
    }
}
