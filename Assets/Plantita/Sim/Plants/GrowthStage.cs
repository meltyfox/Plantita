namespace Plantita.Sim.Plants
{
    /// <summary>A tray's stages in growth order.</summary>
    public enum GrowthStage
    {
        /// <summary>Cuttings rooting or seed germinating in a propagation tray.</summary>
        Propagating = 0,

        /// <summary>A rooted young plant in a small pot. Waits for potting on once grown.</summary>
        Liner = 1,

        /// <summary>Potted on into its sale pot. Sellable once grown.</summary>
        Finished = 2,

        /// <summary>A finished tray kept too long. Still sellable; no rule moves a tray here in the current game.</summary>
        Overgrown = 3,
    }

    public static class GrowthStages
    {
        public const int Count = (int)GrowthStage.Overgrown + 1;
    }
}
