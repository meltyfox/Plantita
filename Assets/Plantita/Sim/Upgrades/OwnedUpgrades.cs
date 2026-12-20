using System;
using System.Collections.Generic;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;

namespace Plantita.Sim.Upgrades
{
    public enum UpgradePurchase
    {
        Bought,
        NotEnoughMoney,
        AlreadyOwned,

        /// <summary>The nursery's tier doesn't allow it yet.</summary>
        Locked,

        /// <summary>Not in the catalogue, the wrong scope for how it was bought, or the bench doesn't exist.</summary>
        NotAvailable,
    }

    /// <summary>
    /// The upgrades the nursery owns and what they add up to. Nursery-wide upgrades are owned once; bench upgrades are
    /// fitted to one bench (a row of slots) at a time. Multipliers of the same effect multiply, warmth adds up, and
    /// light floors and cooling limits take the strongest.
    /// </summary>
    public sealed class OwnedUpgrades : IBenchModifiers, IEnergyUse
    {
        private readonly Wallet wallet;
        private readonly List<IUpgradeDefinition> catalogue;
        private readonly HashSet<IUpgradeDefinition> owned = new HashSet<IUpgradeDefinition>();
        private readonly HashSet<(IUpgradeDefinition upgrade, int bench)> fitted = new HashSet<(IUpgradeDefinition, int)>();

        public OwnedUpgrades(Wallet wallet, IEnumerable<IUpgradeDefinition> catalogue)
        {
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.catalogue = new List<IUpgradeDefinition>(catalogue ?? Array.Empty<IUpgradeDefinition>());
            this.catalogue.RemoveAll(upgrade => upgrade == null);
        }

        /// <summary>Whether the nursery's tier allows a tier number. Null allows everything.</summary>
        public Func<int, bool> TierAllows { get; set; }

        public bool IsTierAllowed(IUpgradeDefinition upgrade) => upgrade != null && (TierAllows == null || TierAllows(upgrade.Tier));

        /// <summary>Every upgrade on sale, in display order.</summary>
        public IReadOnlyList<IUpgradeDefinition> Catalogue => catalogue;

        /// <summary>Raised after an upgrade is bought: with the bench it was fitted to, or -1 for a nursery-wide one.</summary>
        public event Action<IUpgradeDefinition, int> Bought;

        /// <summary>Raised after a running upgrade, such as staff or a tariff, is ended.</summary>
        public event Action<IUpgradeDefinition> Ended;

        /// <summary>Whether a nursery-wide upgrade is owned, or a bench upgrade is fitted to any bench.</summary>
        public bool Owns(IUpgradeDefinition upgrade)
        {
            if (upgrade == null)
                return false;
            if (upgrade.Scope == UpgradeScope.Nursery)
                return owned.Contains(upgrade);
            foreach (var pair in fitted)
                if (pair.upgrade == upgrade)
                    return true;
            return false;
        }

        /// <summary>Whether the nursery owns an upgrade with this id, anywhere.</summary>
        public bool Owns(string id)
        {
            foreach (var upgrade in catalogue)
                if (upgrade.Id == id && Owns(upgrade))
                    return true;
            return false;
        }

        public bool IsFitted(IUpgradeDefinition upgrade, int bench) => fitted.Contains((upgrade, bench));

        public UpgradePurchase TryBuy(IUpgradeDefinition upgrade)
        {
            if (upgrade == null || !catalogue.Contains(upgrade) || upgrade.Scope != UpgradeScope.Nursery)
                return UpgradePurchase.NotAvailable;
            if (owned.Contains(upgrade))
                return UpgradePurchase.AlreadyOwned;
            if (!IsTierAllowed(upgrade))
                return UpgradePurchase.Locked;
            if (!wallet.TrySpend(upgrade.Price, MoneyReason.Upgrades))
                return UpgradePurchase.NotEnoughMoney;

            owned.Add(upgrade);
            Bought?.Invoke(upgrade, -1);
            return UpgradePurchase.Bought;
        }

        public UpgradePurchase TryFit(IUpgradeDefinition upgrade, int bench)
        {
            if (upgrade == null || !catalogue.Contains(upgrade) || upgrade.Scope != UpgradeScope.Bench || bench < 0)
                return UpgradePurchase.NotAvailable;
            if (fitted.Contains((upgrade, bench)))
                return UpgradePurchase.AlreadyOwned;
            if (!IsTierAllowed(upgrade))
                return UpgradePurchase.Locked;
            if (!wallet.TrySpend(upgrade.Price, MoneyReason.Upgrades))
                return UpgradePurchase.NotEnoughMoney;

            fitted.Add((upgrade, bench));
            Bought?.Invoke(upgrade, bench);
            return UpgradePurchase.Bought;
        }

        /// <summary>Stops a nursery-wide upgrade with a weekly cost, such as letting staff go. Nothing is refunded.</summary>
        public bool TryEnd(IUpgradeDefinition upgrade)
        {
            if (upgrade == null || upgrade.WeeklyCost <= 0 || !owned.Remove(upgrade))
                return false;
            Ended?.Invoke(upgrade);
            return true;
        }

        /// <summary>Pence a week everything owned costs to keep running.</summary>
        public int WeeklyCost
        {
            get
            {
                var total = 0;
                foreach (var upgrade in owned)
                    total += Math.Max(0, upgrade.WeeklyCost);
                foreach (var pair in fitted)
                    total += Math.Max(0, pair.upgrade.WeeklyCost);
                return total;
            }
        }

        /// <summary>Product of every owned nursery-wide multiplier of this effect; 1 when there are none.</summary>
        public double NurseryMultiplier(UpgradeEffect effect)
        {
            var result = 1.0;
            foreach (var upgrade in owned)
                foreach (var modifier in upgrade.Modifiers)
                    if (modifier.Effect == effect)
                        result *= Math.Max(0, modifier.Value);
            return result;
        }

        /// <summary>Sum of every owned nursery-wide value of this effect.</summary>
        public double NurseryTotal(UpgradeEffect effect)
        {
            var result = 0.0;
            foreach (var upgrade in owned)
                foreach (var modifier in upgrade.Modifiers)
                    if (modifier.Effect == effect)
                        result += modifier.Value;
            return result;
        }

        public bool HasNurseryEffect(UpgradeEffect effect)
        {
            foreach (var upgrade in owned)
                foreach (var modifier in upgrade.Modifiers)
                    if (modifier.Effect == effect)
                        return true;
            return false;
        }

        // ---- IBenchModifiers ----

        public double AdjustLight(BenchSlot slot, double light)
        {
            light *= NurseryMultiplier(UpgradeEffect.Light);
            var floor = Strongest(slot, UpgradeEffect.LightFloor, Math.Max, double.MinValue);
            return floor > light ? floor : light;
        }

        public double AdjustTemperature(BenchSlot slot, double temperature)
        {
            temperature += Sum(slot, UpgradeEffect.Warmth);
            var limit = Strongest(slot, UpgradeEffect.CoolingLimit, Math.Min, double.MaxValue);
            return temperature > limit ? limit : temperature;
        }

        public double AdjustDrying(BenchSlot slot, double dryingRate) => dryingRate * Product(slot, UpgradeEffect.Drying);

        public bool AutoWaters(BenchSlot slot) => Covers(slot, UpgradeEffect.AutoWater);

        // ---- IEnergyUse ----

        public double HeatLossMultiplier => NurseryMultiplier(UpgradeEffect.HeatLoss);

        public bool HasFixedEnergyPrice => HasNurseryEffect(UpgradeEffect.FixedEnergyPrice);

        /// <summary>
        /// kWh a day the fitted equipment uses across these slots. Lights draw power only while daylight is below their
        /// floor; everything else runs whenever the slot is owned.
        /// </summary>
        public double EquipmentEnergyPerDay(IReadOnlyList<BenchSlot> slots, double daylight)
        {
            var kWh = 0.0;
            foreach (var slot in slots)
            {
                if (!slot.IsOwned)
                    continue;
                foreach (var upgrade in UpgradesCovering(slot))
                {
                    if (upgrade.EnergyPerSlotPerDay <= 0 || !IsWorking(upgrade, daylight * slot.LightFactor))
                        continue;
                    kWh += upgrade.EnergyPerSlotPerDay;
                }
            }
            return kWh;
        }

        private static bool IsWorking(IUpgradeDefinition upgrade, double light)
        {
            foreach (var modifier in upgrade.Modifiers)
                if (modifier.Effect == UpgradeEffect.LightFloor && light >= modifier.Value)
                    return false;
            return true;
        }

        // ---- Helpers ----

        private IEnumerable<IUpgradeDefinition> UpgradesCovering(BenchSlot slot)
        {
            foreach (var upgrade in owned)
                yield return upgrade;
            foreach (var pair in fitted)
                if (pair.bench == slot.Coord.Z)
                    yield return pair.upgrade;
        }

        private bool Covers(BenchSlot slot, UpgradeEffect effect)
        {
            foreach (var upgrade in UpgradesCovering(slot))
                foreach (var modifier in upgrade.Modifiers)
                    if (modifier.Effect == effect)
                        return true;
            return false;
        }

        private double Sum(BenchSlot slot, UpgradeEffect effect)
        {
            var result = 0.0;
            foreach (var upgrade in UpgradesCovering(slot))
                foreach (var modifier in upgrade.Modifiers)
                    if (modifier.Effect == effect)
                        result += modifier.Value;
            return result;
        }

        private double Product(BenchSlot slot, UpgradeEffect effect)
        {
            var result = 1.0;
            foreach (var upgrade in UpgradesCovering(slot))
                foreach (var modifier in upgrade.Modifiers)
                    if (modifier.Effect == effect)
                        result *= Math.Max(0, modifier.Value);
            return result;
        }

        private double Strongest(BenchSlot slot, UpgradeEffect effect, Func<double, double, double> pick, double none)
        {
            var result = none;
            foreach (var upgrade in UpgradesCovering(slot))
                foreach (var modifier in upgrade.Modifiers)
                    if (modifier.Effect == effect)
                        result = pick(result, modifier.Value);
            return result;
        }
    }
}
