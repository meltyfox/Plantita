namespace Plantita.Sim.Plants
{
    /// <summary>
    /// Tuning data for one species, as the sim sees it. The Unity layer implements this on a
    /// ScriptableObject; the sim reads through the interface on every tick, so Inspector edits
    /// made during Play take effect immediately.
    /// </summary>
    public interface ISpeciesDefinition
    {
        string DisplayName { get; }

        /// <summary>Sim seconds a plant spends in this stage before advancing. Ignored for the final stage.</summary>
        double GetSecondsInStage(GrowthStage stage);
    }
}
