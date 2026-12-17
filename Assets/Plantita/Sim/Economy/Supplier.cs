using System;
using System.Collections.Generic;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// The trade supplier: sells plugs, seed, mother plants and pots, paid from the wallet.
    /// Every species in the catalogue is on sale; each species' Tier is authored but not checked here.
    /// </summary>
    public sealed class Supplier : IStockSupplier
    {
        private readonly Wallet wallet;
        private readonly List<ISpeciesDefinition> catalogue;

        public Supplier(Wallet wallet, IEnumerable<ISpeciesDefinition> catalogue)
        {
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.catalogue = new List<ISpeciesDefinition>(catalogue ?? throw new ArgumentNullException(nameof(catalogue)));
        }

        /// <summary>Every species the supplier sells, in display order.</summary>
        public IReadOnlyList<ISpeciesDefinition> Catalogue => catalogue;

        public bool IsAvailable(ISpeciesDefinition species) => species != null && catalogue.Contains(species);

        public StockPurchase TryBuyTrayStock(ISpeciesDefinition species, PropagationSource source, int count)
        {
            if (!IsAvailable(species) || source == PropagationSource.Cutting || !species.CanPropagateFrom(source))
                return StockPurchase.NotAvailable;

            return Pay(Pricing.TrayStockCost(species, source, count));
        }

        public StockPurchase TryBuyMotherPlant(ISpeciesDefinition species) =>
            IsAvailable(species) ? Pay(species.MotherPlantPrice) : StockPurchase.NotAvailable;

        public StockPurchase TryPayForPottingOn(ISpeciesDefinition species, int count) =>
            Pay(Pricing.PottingOnCost(species, count));

        private StockPurchase Pay(int pence) => wallet.TrySpend(pence) ? StockPurchase.Bought : StockPurchase.NotEnoughMoney;
    }
}
