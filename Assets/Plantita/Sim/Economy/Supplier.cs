using System;
using System.Collections.Generic;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// The trade supplier: sells plugs, seed, mother plants and pots, paid from the wallet. Plugs and mother plants are
    /// sold only once StockUnlocks allows them; each species' Tier is authored but not checked here.
    /// </summary>
    public sealed class Supplier : IStockSupplier
    {
        private readonly Wallet wallet;
        private readonly List<ISpeciesDefinition> catalogue;
        private readonly StockUnlocks unlocks;

        /// <param name="unlocks">Null sells everything from the start.</param>
        public Supplier(Wallet wallet, IEnumerable<ISpeciesDefinition> catalogue, StockUnlocks unlocks = null)
        {
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.unlocks = unlocks;
            this.catalogue = new List<ISpeciesDefinition>(catalogue ?? throw new ArgumentNullException(nameof(catalogue)));
        }

        /// <summary>Every species the supplier sells, in display order.</summary>
        public IReadOnlyList<ISpeciesDefinition> Catalogue => catalogue;

        public bool IsAvailable(ISpeciesDefinition species) => species != null && catalogue.Contains(species);

        public StockPurchase TryBuyTrayStock(ISpeciesDefinition species, PropagationSource source, int count)
        {
            if (!IsAvailable(species) || source == PropagationSource.Cutting || !species.CanPropagateFrom(source))
                return StockPurchase.NotAvailable;
            if (source == PropagationSource.Plug && !IsUnlocked(species, StockKind.Plug))
                return StockPurchase.Locked;

            return Pay(Pricing.TrayStockCost(species, source, count), MoneyReason.Stock);
        }

        public StockPurchase TryBuyMotherPlant(ISpeciesDefinition species) =>
            !IsAvailable(species) ? StockPurchase.NotAvailable
            : !IsUnlocked(species, StockKind.MotherPlant) ? StockPurchase.Locked
            : Pay(Pricing.MotherPlantCost(species), MoneyReason.Stock);

        public bool IsUnlocked(ISpeciesDefinition species, StockKind kind) => unlocks == null || unlocks.IsUnlocked(species, kind);

        public StockPurchase TryPayForPottingOn(ISpeciesDefinition species, int count) =>
            Pay(Pricing.PottingOnCost(species, count), MoneyReason.Potting);

        private StockPurchase Pay(int pence, MoneyReason reason) => wallet.TrySpend(pence, reason) ? StockPurchase.Bought : StockPurchase.NotEnoughMoney;
    }
}
