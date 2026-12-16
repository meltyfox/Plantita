using System;
using System.Collections.Generic;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Economy
{
    public enum UnlockResult
    {
        Unlocked,
        AlreadyUnlocked,
        NotEnoughMoney,
        NotInCatalogue,
    }

    /// <summary>Which species the player may grow, and payment for seeds and unlocks.</summary>
    public sealed class SeedShop : ISeedSupplier
    {
        private readonly Wallet wallet;
        private readonly List<ISpeciesDefinition> catalogue;
        private readonly HashSet<ISpeciesDefinition> unlocked = new HashSet<ISpeciesDefinition>();

        public SeedShop(Wallet wallet, IEnumerable<ISpeciesDefinition> catalogue)
        {
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.catalogue = new List<ISpeciesDefinition>(catalogue ?? throw new ArgumentNullException(nameof(catalogue)));

            foreach (var species in this.catalogue)
                if (species.UnlockedAtStart)
                    unlocked.Add(species);
        }

        /// <summary>Every species the shop sells, unlocked or not, in display order.</summary>
        public IReadOnlyList<ISpeciesDefinition> Catalogue => catalogue;

        /// <summary>Raised after a species is unlocked.</summary>
        public event Action<ISpeciesDefinition> SpeciesUnlocked;

        public bool IsUnlocked(ISpeciesDefinition species) => unlocked.Contains(species);

        /// <summary>Unlocked species in catalogue order. Allocates, so call it on change rather than every tick.</summary>
        public List<ISpeciesDefinition> GetUnlockedSpecies() => catalogue.FindAll(unlocked.Contains);

        public UnlockResult TryUnlock(ISpeciesDefinition species)
        {
            if (species == null || !catalogue.Contains(species))
                return UnlockResult.NotInCatalogue;
            if (unlocked.Contains(species))
                return UnlockResult.AlreadyUnlocked;
            if (!wallet.TrySpend(species.UnlockCost))
                return UnlockResult.NotEnoughMoney;

            unlocked.Add(species);
            SpeciesUnlocked?.Invoke(species);
            return UnlockResult.Unlocked;
        }

        public SeedPurchase TryBuySeed(ISpeciesDefinition species)
        {
            if (!unlocked.Contains(species))
                return SeedPurchase.SpeciesLocked;

            return wallet.TrySpend(species.SeedCost) ? SeedPurchase.Bought : SeedPurchase.NotEnoughMoney;
        }
    }
}
