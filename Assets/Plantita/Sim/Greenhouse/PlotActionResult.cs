namespace Plantita.Sim.Greenhouse
{
    /// <summary>
    /// What happened when the player acted on a plot. Failures are results rather than exceptions
    /// because they are ordinary play (tapping a growing plant to harvest it), not bugs.
    /// </summary>
    public enum PlotActionResult
    {
        Planted,
        Watered,
        Harvested,
        OutOfBounds,
        PlotOccupied,
        PlotEmpty,
        NotFullyGrown,
        NoSeedSelected,
        NotEnoughMoney,
        SpeciesLocked,
    }

    public static class PlotActionResults
    {
        public static bool Succeeded(this PlotActionResult result) =>
            result == PlotActionResult.Planted ||
            result == PlotActionResult.Watered ||
            result == PlotActionResult.Harvested;
    }
}
