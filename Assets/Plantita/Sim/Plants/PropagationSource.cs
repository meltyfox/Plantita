namespace Plantita.Sim.Plants
{
    /// <summary>How a tray was started. Each trades cost against time.</summary>
    public enum PropagationSource
    {
        /// <summary>Bought young plants. Most expensive; skip propagation and start as liners.</summary>
        Plug,

        /// <summary>Cheapest, slowest (adds germination time), and only part of the tray comes up.</summary>
        Seed,

        /// <summary>Free cuttings taken from a mother plant on the bench.</summary>
        Cutting,
    }
}
