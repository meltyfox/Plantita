namespace Plantita.Sim
{
    /// <summary>
    /// Stable handle on the sim core assembly, so tests and tooling can inspect it
    /// (for example, to check it stays free of UnityEngine) without depending on
    /// whichever gameplay types happen to exist yet.
    /// </summary>
    public static class SimCoreAssembly
    {
        public const string Name = "Plantita.Sim";
    }
}
