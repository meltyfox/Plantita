using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class RunningCostsTests
    {
        private Simulation sim;
        private FakeEconomySettings settings;
        private FakeClimateSettings climate;
        private FakeSpecies pothos;

        [SetUp]
        public void CreateSettings()
        {
            sim = new Simulation();
            pothos = new FakeSpecies { Name = "Pothos", Base = 100 };
            settings = new FakeEconomySettings { Money = 10_000, DayLength = 3, Starter = pothos };
            climate = new FakeClimateSettings();
        }

        private Nursery CreateNursery(int width = 2, int depth = 2) =>
            new Nursery(sim, width, depth, settings, climate, new ISpeciesDefinition[] { pothos }, seed: 1);

        private void RunDays(double days) => sim.Clock.RunTicks((int)(days * settings.DayLength * SimClock.TicksPerSecond));

        private static SlotCoord StarterTrayCoord(Nursery nursery)
        {
            foreach (var slot in nursery.Glasshouse.Slots)
                if (slot.Tray != null)
                    return slot.Coord;
            Assert.Fail("No starter tray.");
            return default;
        }

        // ---- Wallet ----

        [Test]
        public void Charge_TakesCashFirst_ThenRunsUpAnOverdraft()
        {
            var wallet = new Wallet(300);
            var seen = new List<int>();
            wallet.MoneyChanged += seen.Add;

            wallet.Charge(500, MoneyReason.Heating);

            Assert.That(wallet.Money, Is.EqualTo(0));
            Assert.That(wallet.Overdraft, Is.EqualTo(200));
            Assert.That(wallet.Balance, Is.EqualTo(-200));
            Assert.That(wallet.IsOverdrawn, Is.True);
            Assert.That(seen, Is.EqualTo(new[] { -200 }));
        }

        [Test]
        public void Earn_ClearsTheOverdraftBeforeAddingCash()
        {
            var wallet = new Wallet(0);
            wallet.Charge(500, MoneyReason.Overheads);

            wallet.Earn(300, MoneyReason.Sales);
            Assert.That(wallet.Overdraft, Is.EqualTo(200));
            Assert.That(wallet.Money, Is.EqualTo(0));

            wallet.Earn(450, MoneyReason.Sales);
            Assert.That(wallet.Overdraft, Is.EqualTo(0));
            Assert.That(wallet.Money, Is.EqualTo(250));
        }

        [Test]
        public void Purchases_NeverUseTheOverdraft()
        {
            var wallet = new Wallet(0);
            wallet.Charge(100, MoneyReason.Water);

            Assert.That(wallet.TrySpend(1, MoneyReason.Stock), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(-100));
        }

        [Test]
        public void Ledger_AddsUpTheWeekByReason_AndStartsAfreshAfterClosing()
        {
            var wallet = new Wallet(1000);
            var ledger = new WeeklyLedger(wallet);

            wallet.Earn(600, MoneyReason.Sales);
            wallet.Earn(400, MoneyReason.Sales);
            wallet.TrySpend(300, MoneyReason.Stock);
            wallet.Charge(200, MoneyReason.Heating);

            var report = ledger.Close(1);
            Assert.That(report.WeekNumber, Is.EqualTo(1));
            Assert.That(report[MoneyReason.Sales], Is.EqualTo(1000));
            Assert.That(report[MoneyReason.Stock], Is.EqualTo(-300));
            Assert.That(report[MoneyReason.Heating], Is.EqualTo(-200));
            Assert.That(report[MoneyReason.Water], Is.EqualTo(0));
            Assert.That(report.MoneyIn, Is.EqualTo(1000));
            Assert.That(report.MoneyOut, Is.EqualTo(500));
            Assert.That(report.Net, Is.EqualTo(500));
            Assert.That(report.ClosingBalance, Is.EqualTo(1500));
            Assert.That(report.Reasons, Is.EqualTo(new[] { MoneyReason.Sales, MoneyReason.Stock, MoneyReason.Heating }));

            Assert.That(ledger.Close(2).MoneyIn, Is.EqualTo(0));
        }

        // ---- Heating ----

        [Test]
        public void Zone_HeatsOnlyTheGapUpToItsTarget_AfterTheSun()
        {
            var zone = new Zone("Test", 16, solarGainAtFullSun: 8);

            Assert.That(zone.HeatingDegrees(outsideTemperature: 4, daylight: 0.5), Is.EqualTo(8));
            Assert.That(zone.HeatingDegrees(outsideTemperature: 10, daylight: 1), Is.EqualTo(0), "Sun alone reaches 18°C.");

            zone.HeatTarget = null;
            Assert.That(zone.HeatingDegrees(outsideTemperature: -5, daylight: 0), Is.EqualTo(0), "Heating off.");
        }

        [Test]
        public void Heating_IsTheGapTimesOwnedSlotsTimesHeatLossTimesThePrice()
        {
            settings.HeatTarget = 15;
            settings.HeatLoss = 0.5;
            settings.EnergyPrice = _ => 20;
            settings.BenchWidth = 2;
            settings.BenchDepth = 1;
            climate.Temperature = _ => 5;
            climate.Daylight = _ => 0;
            var nursery = CreateNursery(width: 4, depth: 2);

            // 10 °C over 2 owned slots at 0.5 kWh each is 10 kWh a day; at 20p that's £2 a day.
            Assert.That(nursery.Costs.HeatingPerDay(5, 0), Is.EqualTo(200).Within(1e-9));

            RunDays(3);
            Assert.That(nursery.Costs.HeatingThisWeek, Is.EqualTo(600).Within(1));
        }

        [Test]
        public void TurningTheHeatingOff_StopsTheHeatingBill()
        {
            settings.HeatLoss = 1;
            climate.Temperature = _ => 0;
            var nursery = CreateNursery();
            nursery.Glasshouse.Zones[0].HeatTarget = null;

            RunDays(2);

            Assert.That(nursery.Costs.HeatingThisWeek, Is.EqualTo(0));
        }

        [Test]
        public void Watering_RunsUpTheWaterBill()
        {
            settings.WaterCost = 15;
            var nursery = CreateNursery();

            // The starter kit's mother plant and tray of cuttings.
            nursery.Glasshouse.TryWater(new SlotCoord(0, 0));
            Assert.That(nursery.Glasshouse.TryWater(StarterTrayCoord(nursery)), Is.EqualTo(SlotActionResult.Watered));

            Assert.That(nursery.Costs.WaterThisWeek, Is.EqualTo(30));
        }

        // ---- Weekly billing ----

        [Test]
        public void EndOfWeek_BillsHeatingWaterAndOverheadsInWholePounds_AndReportsTheWeek()
        {
            settings.HeatTarget = 15;
            settings.HeatLoss = 0.1;
            settings.EnergyPrice = _ => 10;
            settings.WaterCost = 10;
            settings.Overheads = 500;
            climate.Temperature = _ => 5;
            climate.Daylight = _ => 0;
            var nursery = CreateNursery();
            WeekReport reported = null;
            nursery.WeekReported += report => reported = report;

            nursery.Glasshouse.TryWater(new SlotCoord(0, 0));
            RunDays(6.9);
            Assert.That(reported, Is.Null, "Nothing is billed before Sunday ends.");

            RunDays(0.2);

            // 10 °C x 4 slots x 0.1 kWh x 10p = 40p a day, £2.80 a week, billed as £3. Water 10p rounds up to £1.
            Assert.That(reported, Is.Not.Null);
            Assert.That(reported.WeekNumber, Is.EqualTo(1));
            Assert.That(reported[MoneyReason.Heating], Is.EqualTo(-300));
            Assert.That(reported[MoneyReason.Water], Is.EqualTo(-100));
            Assert.That(reported[MoneyReason.Overheads], Is.EqualTo(-500));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(10_000 - 900));
            Assert.That(nursery.LastWeek, Is.SameAs(reported));
            Assert.That(nursery.Costs.HeatingThisWeek, Is.LessThan(40), "A new week starts from nothing.");
        }

        [Test]
        public void BillsCashCantCover_GoOnTheOverdraft_WhichPaysInterestTheWeekAfter()
        {
            settings.Money = 200;
            settings.Overheads = 500;
            settings.Interest = 0.1;
            var nursery = CreateNursery();

            RunDays(7.1);
            Assert.That(nursery.Wallet.Balance, Is.EqualTo(-300));

            RunDays(7);
            // £3 overdraft at 10% is 30p of interest, charged as £1, then another £5 of overheads.
            Assert.That(nursery.LastWeek[MoneyReason.Interest], Is.EqualTo(-100));
            Assert.That(nursery.Wallet.Balance, Is.EqualTo(-900));
        }

        [Test]
        public void Sales_AppearInTheWeeksAccounts()
        {
            var nursery = CreateNursery();
            nursery.Wallet.Earn(2500, MoneyReason.Sales);

            RunDays(7.1);

            Assert.That(nursery.LastWeek[MoneyReason.Sales], Is.EqualTo(2500));
        }

        // ---- Energy market ----

        [Test]
        public void EnergyPrice_FollowsTheSeasonalBase_WithinTheSwing()
        {
            settings.EnergyPrice = yearFraction => yearFraction < 0.5 ? 10 : 20;
            settings.EnergyVolatility = 0.05;
            settings.EnergyMaxSwing = 0.2;
            var nursery = CreateNursery();

            for (var day = 0; day < Calendar.DaysPerYear; day++)
            {
                RunDays(1);
                var basePrice = nursery.Energy.BasePrice;
                Assert.That(nursery.Energy.Price, Is.InRange(basePrice * 0.8 - 1e-9, basePrice * 1.2 + 1e-9), $"Day {day}");
            }
        }

        [Test]
        public void EnergyPrice_IsRepeatableForASeed()
        {
            settings.EnergyVolatility = 0.05;
            settings.EnergyMaxSwing = 0.3;
            settings.ShockChance = 0.2;

            var first = PricesOverAYear(CreateNursery());
            sim = new Simulation();
            var second = PricesOverAYear(CreateNursery());

            Assert.That(second, Is.EqualTo(first));
            Assert.That(new HashSet<double>(first).Count, Is.GreaterThan(10), "The price moves.");
        }

        private List<double> PricesOverAYear(Nursery nursery)
        {
            var prices = new List<double>();
            for (var week = 0; week < Calendar.WeeksPerYear; week++)
            {
                RunDays(7);
                prices.Add(nursery.Energy.Price);
            }
            return prices;
        }

        [Test]
        public void PriceRise_MultipliesThePrice_ForItsWeeks()
        {
            settings.ShockMultiplier = 1.5;
            var nursery = CreateNursery();
            var started = 0;
            nursery.Energy.PriceRiseStarted += () => started++;

            nursery.Energy.StartPriceRise(2);
            Assert.That(nursery.Energy.Price, Is.EqualTo(15).Within(1e-9));
            Assert.That(started, Is.EqualTo(1));

            RunDays(7.1);
            Assert.That(nursery.Energy.PriceRiseWeeksLeft, Is.EqualTo(1));
            Assert.That(nursery.Energy.IsPriceRise, Is.True);

            RunDays(7);
            Assert.That(nursery.Energy.IsPriceRise, Is.False);
            Assert.That(nursery.Energy.Price, Is.EqualTo(10).Within(1e-9));
        }

        [Test]
        public void PriceRises_StartByChance()
        {
            settings.ShockChance = 1;
            var nursery = CreateNursery();

            RunDays(7.1);

            Assert.That(nursery.Energy.IsPriceRise, Is.True);
            Assert.That(nursery.Energy.PriceRiseWeeksLeft, Is.EqualTo(settings.ShockWeeks));
        }
    }
}
