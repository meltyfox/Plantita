using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class NurseryTests
    {
        private Simulation sim;
        private FakeEconomySettings settings;
        private FakeClimateSettings climate;
        private FakeSpecies pothos;
        private Nursery nursery;

        [SetUp]
        public void CreateNursery()
        {
            sim = new Simulation();
            pothos = new FakeSpecies { Name = "Pothos", Base = 100 };
            settings = new FakeEconomySettings { Money = 1000, DayLength = 3, Starter = pothos };
            climate = new FakeClimateSettings();
            nursery = new Nursery(sim, 4, 2, settings, climate, new ISpeciesDefinition[] { pothos }, seed: 1);
        }

        private void RunDays(double days) => sim.Clock.RunTicks((int)(days * settings.DayLength * SimClock.TicksPerSecond));

        /// <summary>
        /// Grows a tray to ready. Below full satisfaction it grows that much slower and sells at fewer stars; a tray's
        /// quality is fixed once it's ready, so trays already finished keep theirs.
        /// </summary>
        private BenchSlot FinishedTray(SlotCoord coord, int count, double satisfaction = 1)
        {
            var slot = nursery.Glasshouse.GetSlot(coord);
            if (!slot.IsEmpty)
                Assert.Fail($"Slot {coord} is taken.");
            pothos.AlwaysHappyWithLight = satisfaction >= 1;
            pothos.LightCurve = _ => satisfaction;
            nursery.Glasshouse.TryPlaceFreeTray(coord, pothos, PropagationSource.Plug, count);
            RunDays(pothos.DaysPerStage[1] / satisfaction + 0.5);
            Assert.That(nursery.Glasshouse.TryPotOn(coord), Is.EqualTo(SlotActionResult.PottedOn));
            RunDays(pothos.DaysPerStage[2] / satisfaction + 0.5);
            Assert.That(slot.Tray.IsReadyToSell, Is.True);
            pothos.AlwaysHappyWithLight = true;
            return slot;
        }

        [Test]
        public void NewNursery_StartsWithMoney_AStarterMotherAndATrayOfItsCuttings()
        {
            Assert.That(nursery.Wallet.Money, Is.EqualTo(1000));
            Assert.That(nursery.Calendar.Weekday, Is.EqualTo(Weekday.Monday));

            var mother = nursery.Glasshouse.GetSlot(new SlotCoord(0, 0)).Mother;
            var cuttings = nursery.Glasshouse.GetSlot(new SlotCoord(1, 0)).Tray;
            Assert.That(mother.Species, Is.SameAs(pothos));
            Assert.That(cuttings.Species, Is.SameAs(pothos));
            Assert.That(cuttings.Source, Is.EqualTo(PropagationSource.Cutting));
            Assert.That(cuttings.Count, Is.EqualTo(24));
        }

        [Test]
        public void ADay_IsTheSettingsDayLength_InSimSeconds()
        {
            sim.Clock.RunTicks(3 * SimClock.TicksPerSecond);

            Assert.That(nursery.Day.Day, Is.EqualTo(2));
        }

        [Test]
        public void Trays_GrowInDays_AsTheClockTicks()
        {
            var cuttings = nursery.Glasshouse.GetSlot(new SlotCoord(1, 0)).Tray;

            RunDays(pothos.DaysPerStage[0]);

            Assert.That(cuttings.Stage, Is.EqualTo(GrowthStage.Liner));
        }

        [Test]
        public void Winter_Cold_SlowsAnUnheatedTray_ButHeatingKeepsItGrowing()
        {
            climate.Temperature = _ => 5;
            nursery.Glasshouse.Zones[0].HeatTarget = null;
            var cuttings = nursery.Glasshouse.GetSlot(new SlotCoord(1, 0)).Tray;

            RunDays(4);
            Assert.That(cuttings.DaysInStage, Is.EqualTo(2).Within(0.01), "5 °C is halfway between chill (0) and comfort (10).");

            nursery.Glasshouse.Zones[0].HeatTarget = 20;
            RunDays(4);
            Assert.That(cuttings.DaysInStage, Is.EqualTo(6).Within(0.01));
        }

        [Test]
        public void YoungPlantsOfASeedSpecies_UnlockOnceATrayHasGrownThatFar()
        {
            Assert.That(nursery.Glasshouse.TryStartTray(new SlotCoord(2, 0), pothos, PropagationSource.Plug),
                Is.EqualTo(SlotActionResult.NotUnlocked));

            nursery.Glasshouse.TryPlaceFreeTray(new SlotCoord(3, 0), pothos, PropagationSource.Cutting, 6);
            RunDays(pothos.DaysPerStage[0] + 0.5);

            Assert.That(nursery.Unlocks.IsUnlocked(pothos, StockKind.Plug), Is.True);
            Assert.That(nursery.Unlocks.IsUnlocked(pothos, StockKind.MotherPlant), Is.False);
            Assert.That(nursery.Glasshouse.TryStartTray(new SlotCoord(2, 0), pothos, PropagationSource.Plug),
                Is.EqualTo(SlotActionResult.TrayStarted));
        }

        [Test]
        public void BuyingPlugs_ChargesThePlugPricePerPlant()
        {
            nursery.Unlocks.RecordGrown(pothos, GrowthStage.Liner);
            Assert.That(nursery.Glasshouse.TryStartTray(new SlotCoord(2, 0), pothos, PropagationSource.Plug),
                Is.EqualTo(SlotActionResult.TrayStarted));

            Assert.That(nursery.Wallet.Money, Is.EqualTo(1000 - 200), "12 plugs at 20p is £2.40, charged as £2.");
        }

        [Test]
        public void PottingOn_ChargesPotsAndCompostPerPlant()
        {
            nursery.Glasshouse.TryPlaceFreeTray(new SlotCoord(2, 0), pothos, PropagationSource.Plug, 6);
            RunDays(pothos.DaysPerStage[1] + 0.5);

            nursery.Glasshouse.TryPotOn(new SlotCoord(2, 0));

            Assert.That(nursery.Wallet.Money, Is.EqualTo(1000 - 100), "Six pots at 10p round up to the £1 minimum.");
        }

        private Order PostOrder(SalesChannel channel, int quantity, int minStars, int price)
        {
            foreach (var existing in new List<Order>(nursery.Orders.Orders))
                nursery.Orders.Bin(existing);
            var order = new Order(99, channel, pothos, quantity, minStars, price);
            nursery.Orders.Post(order);
            return order;
        }

        [Test]
        public void NewNursery_PostsFullBoards_AndTopsThemUpOnlyAtTheStartOfTheWeek()
        {
            Assert.That(System.Linq.Enumerable.Count(nursery.Orders.OrdersFrom(SalesChannel.Supermarket)), Is.EqualTo(2));
            Assert.That(System.Linq.Enumerable.Count(nursery.Orders.OrdersFrom(SalesChannel.IndependentBuyer)), Is.EqualTo(1));

            var binned = nursery.Orders.Orders[0];
            Assert.That(nursery.Orders.Bin(binned), Is.True);
            RunDays(6);
            Assert.That(System.Linq.Enumerable.Count(nursery.Orders.Orders), Is.EqualTo(2), "Nothing new mid-week.");
            Assert.That(nursery.Orders.Orders, Has.No.Member(binned));

            RunDays(1);
            Assert.That(System.Linq.Enumerable.Count(nursery.Orders.Orders), Is.EqualTo(3), "Monday refills the gap.");
        }

        [Test]
        public void Orders_NeverExpire()
        {
            var first = new List<Order>(nursery.Orders.Orders);
            RunDays(30);
            Assert.That(nursery.Orders.Orders, Is.EquivalentTo(first));
        }

        [Test]
        public void AnOrder_CanOnlyBeFilledInFull_FromReadyTraysOfTheRightQuality()
        {
            var order = PostOrder(SalesChannel.Supermarket, 10, 3, 2500);
            FinishedTray(new SlotCoord(2, 0), 6);
            var before = nursery.Wallet.Money;

            Assert.That(nursery.CountPlantsFor(order), Is.EqualTo(6));
            Assert.That(nursery.CanFill(order), Is.False);
            Assert.That(nursery.TryFillOrder(order), Is.False, "No partial deliveries.");
            Assert.That(nursery.Wallet.Money, Is.EqualTo(before));
            Assert.That(nursery.Glasshouse.GetSlot(new SlotCoord(2, 0)).Tray.Count, Is.EqualTo(6));
            Assert.That(nursery.Orders.Orders, Has.Member(order));
        }

        [Test]
        public void FillingAnOrder_TakesPlantsAcrossTrays_PaysItsPrice_AndLeavesTheBoard()
        {
            var order = PostOrder(SalesChannel.Supermarket, 8, 1, 2500);
            var small = FinishedTray(new SlotCoord(2, 0), 3);
            var large = FinishedTray(new SlotCoord(3, 0), 6);
            var filled = new List<Order>();
            nursery.OrderFilled += filled.Add;
            var before = nursery.Wallet.Money;

            Assert.That(nursery.TryFillOrder(order), Is.True);

            Assert.That(nursery.Wallet.Money, Is.EqualTo(before + 2500));
            Assert.That(small.IsEmpty, Is.True, "The smaller tray goes first, freeing its slot.");
            Assert.That(large.Tray.Count, Is.EqualTo(1));
            Assert.That(nursery.Orders.Orders, Has.No.Member(order));
            Assert.That(filled, Is.EqualTo(new[] { order }));
            Assert.That(nursery.Reputation[Plantita.Sim.Economy.ReputationTrack.Supermarket], Is.EqualTo(settings.SupermarketGain));
        }

        [Test]
        public void FillingAnOrder_UsesTheLowestQualifyingStarsFirst()
        {
            var order = PostOrder(SalesChannel.IndependentBuyer, 4, 1, 900);
            var best = FinishedTray(new SlotCoord(2, 0), 4);
            var worse = FinishedTray(new SlotCoord(3, 0), 4, satisfaction: 0.5);
            Assume.That(best.Tray.QualityStars, Is.EqualTo(3));
            Assume.That(worse.Tray.QualityStars, Is.EqualTo(1));

            Assert.That(nursery.TryFillOrder(order), Is.True);

            Assert.That(worse.IsEmpty, Is.True);
            Assert.That(best.Tray.Count, Is.EqualTo(4), "The 3 star plants are kept for orders that need them.");
            Assert.That(nursery.Reputation[Plantita.Sim.Economy.ReputationTrack.Independent], Is.EqualTo(settings.LocalShopGain));
        }

        [Test]
        public void OrderPrices_AreWholePounds_AtTheChannelRateForTheMinimumStars()
        {
            foreach (var order in nursery.Orders.Orders)
            {
                Assert.That(order.Price % 100, Is.EqualTo(0));
                var exact = order.Quantity * 100 * settings.QualityMultipliers[order.MinStars - 1] * settings.ChannelMultipliers[(int)order.Channel];
                Assert.That(order.Price, Is.EqualTo(System.Math.Max(100, System.Math.Round(exact / 100, System.MidpointRounding.AwayFromZero) * 100)));
            }
        }
    }
}
