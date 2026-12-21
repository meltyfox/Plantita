using System.Collections.Generic;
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
            tray.Stage == GrowthStage.Overgrown ? "Overgrown: losing stars"
            : tray.IsReadyToSell ? $"Ready to sell, prime for {Days(tray.PrimeDaysLeft)}"
            : tray.IsReadyToPotOn ? "Ready for potting"
            : Stage(tray.Stage);

        public static string MotherStatus(MotherPlant mother) =>
            mother.IsStressed ? $"Stressed: recovering, {mother.RecoveryProgress * 100:0}%"
            : mother.HasCuttingsReady ? $"{mother.CuttingsReady} cuttings ready"
            : "Growing cuttings";

        /// <summary>Whole days, rounded up, e.g. "1 day", "12 days".</summary>
        public static string Days(double days)
        {
            var whole = (int)System.Math.Ceiling(System.Math.Max(0, days));
            return whole == 1 ? "1 day" : $"{whole} days";
        }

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
            Sim.Economy.MoneyReason.ShopRent => "Shop rent",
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

        /// <summary>The heating's target, or "Off".</summary>
        public static string HeatTarget(double? celsius) => celsius.HasValue ? Temperature(celsius.Value) : "Off";

        public static string HeatingBroken(int daysLeft) => daysLeft == 1
            ? "The boiler is broken: no heating until tomorrow."
            : $"The boiler is broken: no heating for {daysLeft} more days.";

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

        // ---- Tiers and reputation ----

        public static string ReputationTrack(ReputationTrack track) => track switch
        {
            Sim.Economy.ReputationTrack.Supermarket => "Supermarkets",
            Sim.Economy.ReputationTrack.Independent => "Local shops",
            Sim.Economy.ReputationTrack.Customer => "Customers",
            _ => "Supplier account",
        };

        public static string ReputationHint(ReputationTrack track) => track switch
        {
            Sim.Economy.ReputationTrack.Supermarket => "Fill supermarket orders. Bigger orders follow.",
            Sim.Economy.ReputationTrack.Independent => "Fill local shop orders.",
            Sim.Economy.ReputationTrack.Customer => "Sell plants at the weekly market.",
            _ => "Buy plants and seed, and pay your bills without an overdraft.",
        };

        public static Glyph ReputationGlyph(ReputationTrack track) => track switch
        {
            Sim.Economy.ReputationTrack.Supermarket => Glyph.Cart,
            Sim.Economy.ReputationTrack.Independent => Glyph.Storefront,
            Sim.Economy.ReputationTrack.Customer => Glyph.Heart,
            _ => Glyph.BuyStock,
        };

        public static string TierLine(int number, string name) => $"Tier {number} · {name}";

        public static string NextTier(string name) => $"To become a {name}";

        public const string TopTier = "The top tier: every species and upgrade is open.";

        /// <summary>A requirement's line in the tier checklist, or null for a type the HUD doesn't know.</summary>
        public static string Requirement(Sim.Progression.IRequirement requirement, System.Func<string, string> upgradeName) => requirement switch
        {
            Sim.Progression.ReputationAtLeast r => $"{ReputationTrack(r.Track)} reputation {r.Target}",
            Sim.Progression.OwnsUpgrade u => $"Own {string.Join(" or ", System.Linq.Enumerable.Select(u.AnyOfIds, upgradeName))}",
            Sim.Progression.BenchSlotsAtLeast b => $"{b.Target} bench slots",
            Sim.Progression.LifetimeSalesAtLeast l => $"{Price(l.Target)} of sales in all",
            _ => null,
        };

        /// <summary>Progress beside a requirement: "12 / 20", "£3,000 / £10,000", or nothing for a yes/no one.</summary>
        public static string RequirementProgress(Sim.Progression.IRequirement requirement, int current) => requirement switch
        {
            Sim.Progression.OwnsUpgrade _ => "",
            Sim.Progression.LifetimeSalesAtLeast l => $"{Price(System.Math.Min(current, l.Target))} / {Price(l.Target)}",
            _ => $"{System.Math.Min(current, requirement.Target)} / {requirement.Target}",
        };

        /// <summary>A tier's name for "become a ..." lines, falling back to its number.</summary>
        public static string TierName(Sim.Progression.NurseryTiers tiers, int number) =>
            tiers.Find(number)?.DisplayName ?? $"tier {number} nursery";

        /// <summary>The price on a card the nursery's tier doesn't allow yet.</summary>
        public static string TierLockedPrice(int tier) => $"Tier {tier}";

        public static string TierLockedTooltip(string thing, string tierName) => $"Become a {tierName} to buy {thing}";

        public static string SupermarketsLocked(string tierName) =>
            $"Supermarkets only buy from a {tierName}. Reach that tier and their orders start the Monday after.";

        public const string NewOrdersOnMonday = "New orders arrive on Monday";

        public static string Promoted(string tierName) => $"You're now a {tierName}";

        public const string NowSelling = "New plants to grow";
        public const string NowEquipment = "New equipment";
        public const string NowSupermarketsHeading = "New buyers";
        public const string NowSupermarkets = "Supermarkets now send orders, from next Monday.";

        // ---- Market ----

        public static string MarketLeft(int plantsLeft) => plantsLeft == 0
            ? "The market's full this week. More room on Saturday."
            : plantsLeft == 1 ? "Room for 1 more plant this week. More room every Saturday."
            : $"Room for {plantsLeft} more plants this week. More room every Saturday.";

        public const string MarketEmpty = "Nothing ready to sell. Trays that are ready show up here.";

        public static string MarketSell(int count) => $"Sell {count}";

        public static string MarketSold(int count, string speciesName, int price) =>
            $"Sold {count} {speciesName} at the market for {Price(price)}";

        public static string MarketDay(int plants) => $"Market day: room for {plants} plants this week";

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

        // ---- Stock room and plant shop ----

        public const string ToStockButton = "To stock";
        public const string ToShopButton = "To shop";
        public const string ToStockTooltip = "Tap to move this tray to the stock room";
        public const string ToShopTooltip = "Tap to put this tray on the shop's shelves";
        public const string StockRoomEmpty =
            "Move ready trays here from their card to free bench space. Orders take plants from here too.";
        public const string ShopEmpty = "Put ready trays on the shelves from their card or from the stock room.";
        public const string ShopMothballed = "Mothballed: no customers and no rent";
        public const string ShopMothball = "Mothball";
        public const string ShopReopen = "Reopen";

        public static string StockRoomHeader(int trays, int capacity) => $"{trays} of {capacity} trays. Plants here don't grow, but they keep ageing.";

        public static string ShopShelves(int trays, int capacity) => $"Shelves: {trays} of {capacity} trays";

        public static string ShopFootfall(double customersToday)
        {
            var rounded = System.Math.Round(customersToday, 1);
            return rounded == 1 ? "Open: about 1 customer today" : $"Open: about {rounded:0.#} customers today";
        }

        public static string ShopWeek(int sold, int missed) => missed > 0
            ? $"This week: {sold} sold, {missed} found nothing to buy"
            : $"This week: {sold} sold";

        public static string ShopLocked(string tierName) =>
            $"Open your own plant shop from Buy > Equipment once you're a {tierName}.";

        public const string ShopBuyIt = "Open your own plant shop from Buy > Equipment.";

        public static string Each(int pence) => $"{Price(pence)} each";

        public static string PrimeLine(Tray tray) => tray.Stage == GrowthStage.Overgrown
            ? "Overgrown"
            : $"Prime for {Days(tray.PrimeDaysLeft)}";

        public static string RoomMoveFailure(Sim.Rooms.RoomMove result) => result switch
        {
            Sim.Rooms.RoomMove.NotReady => "Only trays ready to sell can move",
            Sim.Rooms.RoomMove.NoRoom => "No room there",
            Sim.Rooms.RoomMove.ShopClosed => "The shop isn't open",
            _ => null,
        };

        // ---- Fresh Start ----

        public const string FreshStartTitle = "Fresh Start";
        public const string FreshStartBust =
            "You're overdrawn with nothing left on the benches. A Fresh Start writes off the debt and gives you a Pothos mature plant and a tray of cuttings.";
        public const string FreshStartAnyTime =
            "Clear the benches and start again with a Pothos mature plant and a tray of cuttings. Your bank balance stays as it is.";
        public const string FreshStartInDebt =
            "Clear the benches and start again: the debt is written off and you get a Pothos mature plant and a tray of cuttings.";

        public static string FreshStartKeeps(int reputationLossPercent) =>
            $"You keep your bench space, equipment, unlocked plants and tier. Reputation drops by {reputationLossPercent}%.";

        public const string FreshStartConfirm = "Start fresh";
        public const string FreshStartButton = "Fresh Start";
        public const string FreshStarted = "Fresh Start: the benches are set up again. Good luck!";
        public const string FreshStartedDebtFree = "Fresh Start: the debt is written off. Good luck!";

        // ---- Events ----

        public const string EventGotIt = "Got it";

        public const string EventNoRoom = "No free bench slot for them";

        /// <summary>The small line under an event choice: what it gives, what it costs, and why it can't be chosen.</summary>
        public static string EventChoiceDetail(int cost, IReadOnlyList<ISpeciesDefinition> plants, bool canAfford, bool hasRoom)
        {
            var parts = new List<string>();
            if (plants.Count > 0)
            {
                var names = new List<string>();
                foreach (var species in plants)
                    if (!names.Contains(species.DisplayName))
                        names.Add(species.DisplayName);
                parts.Add(plants.Count == 1
                    ? $"{string.Join(", ", names)}. Needs a free bench slot"
                    : $"{plants.Count} trays: {string.Join(", ", names)}. Needs {plants.Count} free bench slots");
            }
            if (cost > 0)
                parts.Add(Price(cost));
            if (!hasRoom)
                parts.Add(EventNoRoom);
            else if (!canAfford)
                parts.Add("Not enough money");
            return string.Join(" · ", parts);
        }

        public static string EventMissed(string eventName) => $"Missed: {eventName}";
    }
}
