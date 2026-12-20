using Plantita.Sim.Economy;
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

        /// <summary>A line in the weekly accounts.</summary>
        public static string MoneyReason(MoneyReason reason) => reason switch
        {
            Sim.Economy.MoneyReason.Sales => "Sales",
            Sim.Economy.MoneyReason.Stock => "Plants and seed",
            Sim.Economy.MoneyReason.Potting => "Pots and compost",
            Sim.Economy.MoneyReason.BenchSlots => "Bench space",
            Sim.Economy.MoneyReason.Heating => "Heating",
            Sim.Economy.MoneyReason.Water => "Water",
            Sim.Economy.MoneyReason.Overheads => "Rent and sundries",
            Sim.Economy.MoneyReason.Interest => "Overdraft interest",
            Sim.Economy.MoneyReason.Upgrades => "Upgrades",
            Sim.Economy.MoneyReason.UpgradeRunning => "Wages and tariff",
            _ => "Other",
        };

        /// <summary>Money in or out with its sign: "+£42" or "-£7". Whole pounds, as every bill and sale is.</summary>
        public static string SignedPrice(int pence) => pence < 0 ? $"-{Price(-pence)}" : $"+{Price(pence)}";

        public static string AccountsTitle(int weekNumber) => $"Week {weekNumber} accounts";

        public const string NoAccountsYet = "The first accounts come on Sunday night.";

        public static string Overdrawn(double weeklyInterest) =>
            $"Overdrawn: your next sales pay it off first. Interest is {weeklyInterest * 100:0.#}% a week.";

        /// <summary>Toast at the end of each week.</summary>
        public static string WeekClosed(WeekReport report) =>
            $"Week {report.WeekNumber}: {SignedPrice(report.Net)}. Tap £ for the accounts";

        /// <summary>Energy price in pence per kWh, e.g. "12.4p/kWh".</summary>
        public static string EnergyPrice(double pencePerKWh) => $"{pencePerKWh:0.0}p/kWh";

        public static string PriceRise(int weeksLeft) =>
            weeksLeft == 1 ? "Price rise: 1 more week" : $"Price rise: {weeksLeft} more weeks";

        public static string PriceRiseStarted(double multiplier, int weeks) =>
            $"Energy price rise: +{(multiplier - 1) * 100:0}% for {weeks} weeks";

        /// <summary>The heating's target, or "Off".</summary>
        public static string HeatTarget(double? celsius) => celsius.HasValue ? Temperature(celsius.Value) : "Off";

        public const string HeatingOffNote = "Heating is off: the glasshouse follows the weather.";

        public const string HeatingIdleNote = "The sun is keeping it warm enough today.";

        /// <summary>An upgrade's price on its card: "£300", or "£4/wk" for one that only costs by the week.</summary>
        public static string UpgradePrice(int price, int weeklyCost) =>
            price <= 0 && weeklyCost > 0 ? $"{Price(weeklyCost)}/wk" : Price(price);

        public const string Owned = "Owned";
        public const string AllBenches = "All benches";

        public static string BuyUpgrade(int price, int weeklyCost) =>
            price <= 0 && weeklyCost > 0 ? $"Start · {Price(weeklyCost)}/wk" : $"Buy · {Price(price)}";

        public const string StopUpgrade = "Stop";

        public const string FitByDragging = "Hold and drag onto a bench to fit it.";

        public const string BenchSpaceDetail = "One more slot on the bench. Hold and drag onto empty floor to buy it; each costs a little more than the last.";

        public static string BenchesFitted(int fitted, int benches) => $"Fitted to {fitted} of {benches} benches.";

        public static string UpgradeBought(string name) => $"{name} bought";

        public static string UpgradeFitted(string name) => $"{name} fitted";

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
