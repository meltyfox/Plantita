namespace Plantita.Sim.Sales
{
    /// <summary>Where finished plants are sold. Each pays a different multiple of the species' base price.</summary>
    public enum SalesChannel
    {
        /// <summary>Contracted deliveries: the lowest price, but large and regular.</summary>
        Supermarket,

        /// <summary>The independent buyer's weekly wish list.</summary>
        IndependentBuyer,

        /// <summary>Walk-in customers at the nursery's own plant shop.</summary>
        Direct,
    }
}
