using Plantita.Sim.Plants;

namespace Plantita.Sim.Greenhouse
{
    public enum StockPurchase
    {
        Bought,
        NotEnoughMoney,
        NotAvailable,

        /// <summary>On sale only once the player has grown the species to that stage themselves.</summary>
        Locked,
    }

    /// <summary>
    /// Takes payment for whatever the glasshouse needs from outside: plugs, seed, mother plants and pots.
    /// An interface so the glasshouse needn't know about money, and a glasshouse without one runs for free.
    /// </summary>
    public interface IStockSupplier
    {
        /// <summary>Pays for count plugs, or one tray's worth of seed. Cuttings are free and never reach here.</summary>
        StockPurchase TryBuyTrayStock(ISpeciesDefinition species, PropagationSource source, int count);

        StockPurchase TryBuyMotherPlant(ISpeciesDefinition species);

        /// <summary>Pays for the pots and compost to pot on count liners.</summary>
        StockPurchase TryPayForPottingOn(ISpeciesDefinition species, int count);
    }
}
