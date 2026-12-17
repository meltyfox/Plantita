using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Game.Hud
{
    /// <summary>Player-facing wording, kept together so tone stays consistent and it's one place to localise later.</summary>
    public static class HudText
    {
        public static string Stage(GrowthStage stage) => stage switch
        {
            GrowthStage.Propagating => "Rooting",
            GrowthStage.Liner => "Liners",
            GrowthStage.Finished => "Finished pots",
            GrowthStage.Overgrown => "Overgrown",
            _ => stage.ToString(),
        };

        public static string TrayStatus(Tray tray) =>
            tray.IsReadyToSell ? "Ready to sell"
            : tray.IsReadyToPotOn ? "Ready to pot on"
            : Stage(tray.Stage);

        public static string StockKind(StockKind kind) => kind switch
        {
            Sim.Greenhouse.StockKind.Plug => "plugs",
            Sim.Greenhouse.StockKind.Seed => "seed",
            Sim.Greenhouse.StockKind.Cutting => "cuttings",
            _ => "a mother plant",
        };

        public static string StarWord(int stars) => stars == 1 ? "1 star" : $"{stars} stars";

        /// <summary>Pence as pounds, e.g. £12.50, or £1,250 once the pence stop mattering.</summary>
        public static string Money(int pence)
        {
            var sign = pence < 0 ? "-" : "";
            var abs = System.Math.Abs((long)pence);
            return abs >= 100_000 ? $"{sign}£{abs / 100:N0}" : $"{sign}£{abs / 100}.{abs % 100:00}";
        }

        /// <summary>"Wk 12 · Tue · Spring, Yr 1"</summary>
        public static string Calendar(Calendar calendar) =>
            $"Wk {calendar.WeekOfYear} · {calendar.Weekday.ToString().Substring(0, 3)} · {calendar.Season}, Yr {calendar.Year}";

        public static string Days(int days) => days == 1 ? "1 day" : $"{days} days";
    }
}
