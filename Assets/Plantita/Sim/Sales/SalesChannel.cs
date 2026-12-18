namespace Plantita.Sim.Sales
{
    /// <summary>Where finished plants are sold. Each pays a different multiple of the species' base price.</summary>
    public enum SalesChannel
    {
        /// <summary>Supermarket orders: the lowest price, but large.</summary>
        Supermarket,

        /// <summary>Local shop orders: smaller, and they pay more.</summary>
        IndependentBuyer,

        /// <summary>Walk-in customers at the nursery's own plant shop.</summary>
        Direct,
    }
}
