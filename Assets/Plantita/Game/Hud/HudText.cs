using Plantita.Sim.Plants;

namespace Plantita.Game.Hud
{
    /// <summary>Player-facing wording, kept together so tone stays consistent and it's one place to localise later.</summary>
    public static class HudText
    {
        public static string Stage(GrowthStage stage) => stage switch
        {
            GrowthStage.Seed => "Seed",
            GrowthStage.Sprout => "Sprout",
            GrowthStage.Young => "Growing",
            GrowthStage.Mature => "Ready to harvest",
            _ => stage.ToString(),
        };

        public static string StarWord(int stars) => stars == 1 ? "1 star" : $"{stars} stars";

        /// <summary>Sim seconds as m:ss.</summary>
        public static string Clock(double seconds)
        {
            var whole = seconds <= 0 ? 0 : (int)System.Math.Ceiling(seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }
    }
}
