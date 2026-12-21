using System.Collections.Generic;

namespace Plantita.Sim.Upgrades
{
    /// <summary>Where an upgrade goes: the whole nursery, or one bench (a row of slots) at a time.</summary>
    public enum UpgradeScope
    {
        Nursery,
        Bench,
    }

    /// <summary>What an upgrade changes. Each modifier's Value means something different per effect; see each entry.</summary>
    public enum UpgradeEffect
    {
        /// <summary>Multiplies the heat the glasshouse loses, so the heating's energy. 0.85 is 15% less.</summary>
        HeatLoss,

        /// <summary>Multiplies daylight reaching the benches. 0.95 is 5% less.</summary>
        Light,

        /// <summary>°C added to the slots it covers, on top of the zone's temperature.</summary>
        Warmth,

        /// <summary>Lowest light the slots it covers get, 0 to 1, topping up dull days.</summary>
        LightFloor,

        /// <summary>Highest °C the slots it covers reach: vents open above it.</summary>
        CoolingLimit,

        /// <summary>Multiplies how fast compost dries. 0.8 is 20% slower.</summary>
        Drying,

        /// <summary>Waters each tray or plant it covers as soon as it's thirsty. Value unused.</summary>
        AutoWater,

        /// <summary>Extra local shop orders on the board each week.</summary>
        LocalShopOrders,

        /// <summary>Energy at the season's base price, with no market swings or price rises. Value unused.</summary>
        FixedEnergyPrice,

        /// <summary>Extra trays the stock room holds.</summary>
        StockRoomSlots,

        /// <summary>Opens the plant shop for direct sales. Value unused.</summary>
        PlantShop,

        /// <summary>Multiplies the plant shop's footfall. 1.5 is half as many customers again.</summary>
        ShopFootfall,
    }

    public readonly struct UpgradeModifier
    {
        public UpgradeModifier(UpgradeEffect effect, double value)
        {
            Effect = effect;
            Value = value;
        }

        public UpgradeEffect Effect { get; }
        public double Value { get; }
    }

    /// <summary>
    /// One thing the nursery can buy to run better. Implemented by a ScriptableObject, so new upgrades are data:
    /// a price, an optional weekly cost and a list of modifiers.
    /// </summary>
    public interface IUpgradeDefinition
    {
        /// <summary>Stable key for saves and tier requirements.</summary>
        string Id { get; }

        string DisplayName { get; }

        /// <summary>One line for the Equipment card: what it does.</summary>
        string Description { get; }

        /// <summary>Pence to buy, or to fit to one bench.</summary>
        int Price { get; }

        /// <summary>Pence charged every week while it's owned, such as wages or a tariff premium. Zero for most.</summary>
        int WeeklyCost { get; }

        /// <summary>kWh each owned slot it covers uses a day while it's working.</summary>
        double EnergyPerSlotPerDay { get; }

        /// <summary>Nursery tier needed before it's on sale.</summary>
        int Tier { get; }

        UpgradeScope Scope { get; }

        IReadOnlyList<UpgradeModifier> Modifiers { get; }
    }
}
