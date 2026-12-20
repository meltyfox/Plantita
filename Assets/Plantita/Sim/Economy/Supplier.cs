using System;
using System.Collections.Generic;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// The trade supplier: sells plugs, seed, mother plants and pots, paid from the wallet. A species is sold only once
    /// the nursery's tier allows it, and its plugs and mother plants only once StockUnlocks allows them too.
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

        /// <summary>Every species the supplier lists, in display order, including ones the nursery's tier doesn't allow yet.</summary>
        public IReadOnlyList<ISpeciesDefinition> Catalogue => catalogue;

        /// <summary>Whether the nursery's tier allows a tier number. Null allows everything.</summary>
        public Func<int, bool> TierAllows { get; set; }

        /// <summary>The species the nursery's tier allows, in display order.</summary>
        public IReadOnlyList<ISpeciesDefinition> AllowedSpecies
        {
            get
            {
                var allowed = new List<ISpeciesDefinition>();
                foreach (var species in catalogue)
                    if (IsTierAllowed(species))
                        allowed.Add(species);
                return allowed;
            }
        }

        public bool IsTierAllowed(ISpeciesDefinition species) => species != null && (TierAllows == null || TierAllows(species.Tier));

        /// <summary>Multiplies the price of plugs, for a discount. One when there isn't one.</summary>
        public Func<double> PlugPriceMultiplier { get; set; } = () => 1;

        /// <summary>What a tray of this stock costs today, discounts included.</summary>
        public int TrayStockCost(ISpeciesDefinition species, PropagationSource source, int count) =>
            Pricing.TrayStockCost(species, source, count, PlugPriceMultiplier());

        public bool IsAvailable(ISpeciesDefinition species) => species != null && catalogue.Contains(species);

        public StockPurchase TryBuyTrayStock(ISpeciesDefinition species, PropagationSource source, int count)
        {
            if (!IsAvailable(species) || source == PropagationSource.Cutting || !species.CanPropagateFrom(source))
                return StockPurchase.NotAvailable;
            if (!IsTierAllowed(species) || source == PropagationSource.Plug && !IsUnlocked(species, StockKind.Plug))
                return StockPurchase.Locked;

            return Pay(TrayStockCost(species, source, count), MoneyReason.Stock);
        }

        public StockPurchase TryBuyMotherPlant(ISpeciesDefinition species) =>
            !IsAvailable(species) ? StockPurchase.NotAvailable
            : !IsUnlocked(species, StockKind.MotherPlant) ? StockPurchase.Locked
            : Pay(Pricing.MotherPlantCost(species), MoneyReason.Stock);

        /// <summary>Whether this stock is on sale: the tier allows the species and, for plugs and mother plants, it's been grown.</summary>
        public bool IsUnlocked(ISpeciesDefinition species, StockKind kind) =>
            IsTierAllowed(species) && (unlocks == null || unlocks.IsUnlocked(species, kind));

        public StockPurchase TryPayForPottingOn(ISpeciesDefinition species, int count) =>
            Pay(Pricing.PottingOnCost(species, count), MoneyReason.Potting);

        private StockPurchase Pay(int pence, MoneyReason reason) => wallet.TrySpend(pence, reason) ? StockPurchase.Bought : StockPurchase.NotEnoughMoney;
    }
}
