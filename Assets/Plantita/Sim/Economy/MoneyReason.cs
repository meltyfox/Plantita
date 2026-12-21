namespace Plantita.Sim.Economy
{
    /// <summary>What money came in for or went out on, so the weekly accounts can group it.</summary>
    public enum MoneyReason
    {
        Other,
        Sales,
        Stock,
        Potting,
        BenchSlots,
        Heating,
        Water,
        Overheads,
        Interest,
        Upgrades,

        /// <summary>Weekly costs of running upgrades, such as staff wages and a fixed tariff's premium.</summary>
        UpgradeRunning,

        /// <summary>Paid to answer an event, such as a boiler repair.</summary>
        Events,

        /// <summary>The plant shop's weekly rates and utilities.</summary>
        ShopRent,
    }
}
