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
            GrowthStage.Liner => "Young plants",
            GrowthStage.Finished => "Growing to maturity",
            GrowthStage.Overgrown => "Overgrown",
            _ => stage.ToString(),
        };

        public static string TrayStatus(Tray tray) =>
            tray.IsReadyToSell ? "Ready to sell"
            : tray.IsReadyToPotOn ? "Ready for potting"
            : Stage(tray.Stage);

        public static string StockKind(StockKind kind) => kind switch
        {
            Sim.Greenhouse.StockKind.Plug => "young plants",
            Sim.Greenhouse.StockKind.Seed => "seed",
            Sim.Greenhouse.StockKind.Cutting => "cuttings",
            _ => "a mature plant",
        };

        /// <summary>The label on a Buy drawer card.</summary>
        public static string StockCardName(StockKind kind) => kind switch
        {
            Sim.Greenhouse.StockKind.Seed => "Seed",
            Sim.Greenhouse.StockKind.Plug => "Young plants",
            _ => "Mature plant",
        };

        /// <summary>Short text in place of the price on a locked Buy card.</summary>
        public const string LockedPrice = "Grow first";

        /// <summary>Why a Buy card is locked: the player must grow the species to that stage once themselves.</summary>
        public static string UnlockTooltip(string speciesName, StockKind kind) =>
            kind == Sim.Greenhouse.StockKind.MotherPlant
                ? $"Grow {speciesName} to maturity once to buy mature plants"
                : $"Grow {speciesName} to young plants once to buy them";

        /// <summary>Toast when growing a species unlocks buying it at that stage.</summary>
        public static string Unlocked(string speciesName, StockKind kind) =>
            kind == Sim.Greenhouse.StockKind.MotherPlant
                ? $"Mature {speciesName} plants are now in the Buy drawer"
                : $"Young {speciesName} plants are now in the Buy drawer";

        public static string StarWord(int stars) => stars == 1 ? "1 star" : $"{stars} stars";

        /// <summary>A price, which is always whole pounds: "£7", or "£1,250".</summary>
        public static string Price(int pence) => $"£{pence / 100:N0}";

        /// <summary>The wallet balance: pence as pounds, e.g. £12.50, or £1,250 once the pence stop mattering.</summary>
        public static string Money(int pence)
        {
            var sign = pence < 0 ? "-" : "";
            var abs = System.Math.Abs((long)pence);
            return abs >= 100_000 ? $"{sign}£{abs / 100:N0}" : $"{sign}£{abs / 100}.{abs % 100:00}";
        }

        /// <summary>The amount in pounds without the £ sign, e.g. 12.50, or 1,250 once the pence stop mattering.</summary>
        public static string MoneyAmount(int pence) => Money(pence).Replace("£", "");

        /// <summary>"Wk 12 · Yr 1": the season has its own icon and the days are the week bar's segments.</summary>
        public static string Week(Calendar calendar) => $"Wk {calendar.WeekOfYear} · Yr {calendar.Year}";

        public static string Days(int days) => days == 1 ? "1 day" : $"{days} days";

        /// <summary>Whole degrees, e.g. "12°C".</summary>
        public static string Temperature(double celsius) => $"{System.Math.Round(celsius):0}°C";

        /// <summary>Why an action didn't happen, or null for results that need no message.</summary>
        public static string Failure(SlotActionResult result, StockChoice choice) => result switch
        {
            SlotActionResult.NotEnoughMoney => "Not enough money",
            SlotActionResult.NotAvailable => choice.IsNone ? "Not available" : $"{choice.Species.DisplayName} can't be started from {StockKind(choice.Kind)}",
            SlotActionResult.NothingSelected => "Pick a plant first",
            SlotActionResult.NoFreeSlot => "Needs a free slot",
            SlotActionResult.NoCuttingsReady => "No cuttings ready yet",
            SlotActionResult.NotReady => "Not ready yet",
            SlotActionResult.SlotNotOwned => "Buy this bench space first, from Buy > Equipment",
            SlotActionResult.NotUnlocked => choice.IsNone ? "Not unlocked yet" : UnlockTooltip(choice.Species.DisplayName, choice.Kind),
            _ => null,
        };
    }
}
