namespace Plantita.Sim.Timing
{
    /// <summary>Time controls. The value is the multiplier on real time.</summary>
    public enum SimSpeed
    {
        Paused = 0,
        Normal = 1,
        Fast = 3,

        /// <summary>Debug fast-forward for testing seasons and slow species. Not offered to players.</summary>
        Debug = 20,
    }
}
