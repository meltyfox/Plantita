namespace Plantita.Sim.Plants
{
    /// <summary>Maps a plant's average satisfaction to a 1 to 3 star quality.</summary>
    public static class HarvestQuality
    {
        public const int MinStars = 1;
        public const int MaxStars = 3;

        // Global rather than per species, so "3 stars" means the same care for every plant.
        // These move to a balance ScriptableObject once orders and payouts (M3) depend on them.
        public const double TwoStarThreshold = 0.6;
        public const double ThreeStarThreshold = 0.85;

        public static int StarsFor(double averageSatisfaction)
        {
            if (averageSatisfaction >= ThreeStarThreshold)
                return 3;

            return averageSatisfaction >= TwoStarThreshold ? 2 : MinStars;
        }
    }
}
