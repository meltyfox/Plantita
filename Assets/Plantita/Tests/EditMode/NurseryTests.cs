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

        private BenchSlot FinishedTray(SlotCoord coord, int count)
        {
            var slot = nursery.Glasshouse.GetSlot(coord);
            if (!slot.IsEmpty)
                Assert.Fail($"Slot {coord} is taken.");
            nursery.Glasshouse.TryPlaceFreeTray(coord, pothos, PropagationSource.Plug, count);
            RunDays(pothos.DaysPerStage[1] + 0.5);
            Assert.That(nursery.Glasshouse.TryPotOn(coord), Is.EqualTo(SlotActionResult.PottedOn));
            RunDays(pothos.DaysPerStage[2] + 0.5);
            Assert.That(slot.Tray.IsReadyToSell, Is.True);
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
        public void SellingToAChosenContract_DeliversToThatOne()
        {
            var slot = FinishedTray(new SlotCoord(2, 0), 6);
            var offer = nursery.Contracts.Offers[0];
            Assert.That(nursery.Contracts.TryAccept(offer), Is.True);
            var sales = new List<TraySale>();
            nursery.TraySold += sales.Add;

            Assert.That(nursery.TrySellToContract(slot.Coord, offer), Is.EqualTo(SlotActionResult.Sold));
            Assert.That(sales[0].Contract, Is.SameAs(offer));
        }

        [Test]
        public void BuyingPlugs_ChargesThePlugPricePerPlant()
        {
            nursery.Unlocks.RecordGrown(pothos, GrowthStage.Liner);
            Assert.That(nursery.Glasshouse.TryStartTray(new SlotCoord(2, 0), pothos, PropagationSource.Plug),
                Is.EqualTo(SlotActionResult.TrayStarted));

            Assert.That(nursery.Wallet.Money, Is.EqualTo(1000 - 12 * 20));
        }

        [Test]
        public void PottingOn_ChargesPotsAndCompostPerPlant()
        {
            nursery.Glasshouse.TryPlaceFreeTray(new SlotCoord(2, 0), pothos, PropagationSource.Plug, 6);
            RunDays(pothos.DaysPerStage[1] + 0.5);

            nursery.Glasshouse.TryPotOn(new SlotCoord(2, 0));

            Assert.That(nursery.Wallet.Money, Is.EqualTo(1000 - 6 * 10));
        }

        [Test]
        public void SellingToTheBuyer_PaysTheIndependentPrice_ForWhatTheListWants()
        {
            var slot = FinishedTray(new SlotCoord(2, 0), 6);
            var line = nursery.Buyer.WishList[0];
            var wanted = System.Math.Min(6, line.StillWanted);
            var before = nursery.Wallet.Money;
            var sales = new List<TraySale>();
            nursery.TraySold += sales.Add;

            Assert.That(nursery.TrySellToBuyer(slot.Coord), Is.EqualTo(SlotActionResult.Sold));

            Assert.That(sales[0].Count, Is.EqualTo(wanted));
            Assert.That(sales[0].Channel, Is.EqualTo(SalesChannel.IndependentBuyer));
            Assert.That(nursery.Wallet.Money - before, Is.EqualTo(wanted * 100 * 2 * 2), "Base 100, 3 stars x2, independent x2.");
            Assert.That(slot.Tray?.Count ?? 0, Is.EqualTo(6 - wanted));
        }

        [Test]
        public void SellingAWholeTray_ClearsTheSlot()
        {
            settings.MaxPerLine = 50;
            nursery.Buyer.PostNewWishList(new ISpeciesDefinition[] { pothos });
            var slot = FinishedTray(new SlotCoord(2, 0), 1);

            nursery.TrySellToBuyer(slot.Coord);

            Assert.That(slot.IsEmpty, Is.True);
        }

        [Test]
        public void Tend_OnAReadyTray_DeliversToAContractFirst()
        {
            var slot = FinishedTray(new SlotCoord(2, 0), 6);
            var offer = nursery.Contracts.Offers[0];
            nursery.Contracts.TryAccept(offer);
            var sales = new List<TraySale>();
            nursery.TraySold += sales.Add;

            Assert.That(nursery.Tend(slot.Coord, StockChoice.None), Is.EqualTo(SlotActionResult.Sold));

            Assert.That(sales[0].Channel, Is.EqualTo(SalesChannel.Supermarket));
            Assert.That(sales[0].Contract, Is.SameAs(offer));
            Assert.That(sales[0].MoneyEarned, Is.EqualTo(sales[0].Count * offer.PricePerPlant));
        }

        [Test]
        public void ShortDelivery_IsFined_AndCostsReputation()
        {
            nursery.Reputation.Change(10);
            var contract = nursery.Contracts.Offers[0];
            nursery.Contracts.TryAccept(contract);
            var before = nursery.Wallet.Money;

            RunDays(settings.DeliveryInterval);

            var fine = (int)System.Math.Round(contract.PlantsPerDelivery * contract.PricePerPlant * 0.5, System.MidpointRounding.AwayFromZero);
            Assert.That(nursery.Wallet.Money, Is.EqualTo(before - fine));
            Assert.That(nursery.Reputation.Value, Is.EqualTo(7));
        }

        [Test]
        public void ShortDeliveryFine_IsCappedAtTheBalance()
        {
            nursery.Wallet.TrySpend(nursery.Wallet.Money - 5);
            nursery.Contracts.TryAccept(nursery.Contracts.Offers[0]);

            RunDays(settings.DeliveryInterval);

            Assert.That(nursery.Wallet.Money, Is.EqualTo(0));
        }

        [Test]
        public void Buyer_PostsANewWishListEachMonday()
        {
            var changes = 0;
            nursery.Buyer.WishListChanged += () => changes++;

            RunDays(6);
            Assert.That(changes, Is.EqualTo(0));

            RunDays(1);
            Assert.That(changes, Is.EqualTo(1));
        }
    }
}
