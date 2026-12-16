namespace Plantita.Sim.Plants
{
    /// <summary>Stages in growth order. Mature is terminal.</summary>
    public enum GrowthStage
    {
        Seed = 0,
        Sprout = 1,
        Young = 2,
        Mature = 3,
    }

    public static class GrowthStages
    {
        public const int Count = (int)GrowthStage.Mature + 1;
        public const GrowthStage Final = GrowthStage.Mature;
    }
}
