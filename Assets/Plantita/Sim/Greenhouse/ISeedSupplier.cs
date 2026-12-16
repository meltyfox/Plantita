using Plantita.Sim.Plants;

namespace Plantita.Sim.Greenhouse
{
    public enum SeedPurchase
    {
        Bought,
        NotEnoughMoney,
        SpeciesLocked,
    }

    /// <summary>
    /// Where the grid gets a seed when planting. An interface so the grid needn't know about money or unlocks,
    /// and grids without one (the M2 tests, a future sandbox) plant for free.
    /// </summary>
    public interface ISeedSupplier
    {
        SeedPurchase TryBuySeed(ISpeciesDefinition species);
    }
}
