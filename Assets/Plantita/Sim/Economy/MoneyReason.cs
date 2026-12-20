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
    }
}
