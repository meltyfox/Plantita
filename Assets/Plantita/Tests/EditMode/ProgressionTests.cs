using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Progression;
using Plantita.Sim.Sales;
using Plantita.Sim.Timing;
using Plantita.Sim.Upgrades;

namespace Plantita.Tests.EditMode
{
    public class ProgressionTests
    {
        private Simulation sim;
        private FakeEconomySettings settings;
        private FakeClimateSettings climate;
        private FakeSpecies pothos;
        private FakeSpecies snake;
        private FakeUpgrade insulation;
        private FakeUpgrade van;
        private FakeTier hobby;
        private FakeTier market;

        [SetUp]
        public void Create()
        {
            sim = new Simulation();
            pothos = new FakeSpecies { Name = "Pothos", Base = 100, SpeciesTier = 1 };
            snake = new FakeSpecies { Name = "Snake", Base = 200, SpeciesTier = 2 };
            settings = new FakeEconomySettings { Money = 100_000, DayLength = 3, Starter = pothos };
            climate = new FakeClimateSettings();
            insulation = new FakeUpgrade("insulation", UpgradeScope.Nursery, 1000, FakeUpgrade.Mod(UpgradeEffect.HeatLoss, 0.8));
            van = new FakeUpgrade("van", UpgradeScope.Nursery, 1000, FakeUpgrade.Mod(UpgradeEffect.LocalShopOrders, 1)) { Tier = 2 };
            hobby = new FakeTier(1);
            market = new FakeTier(2, opensSupermarkets: true,
                new ReputationAtLeast(ReputationTrack.Customer, 3),
                new OwnsUpgrade(new[] { "insulation", "screen" }));
        }

        private Nursery CreateNursery(bool withTiers = true) =>
            new Nursery(sim, 4, 3, settings, climate, new ISpeciesDefinition[] { pothos, snake }, seed: 1,
                new IUpgradeDefinition[] { insulation, van }, withTiers ? new ITierDefinition[] { market, hobby } : null);

        private void RunDays(double days) => sim.Clock.RunTicks((int)(days * settings.DayLength * SimClock.TicksPerSecond));

        private static int Count(Nursery nursery, SalesChannel channel) => nursery.Orders.OrdersFrom(channel).Count();

        private BenchSlot ReadyTray(Nursery nursery, SlotCoord coord, int count)
        {
            nursery.Glasshouse.TryPlaceFreeTray(coord, pothos, PropagationSource.Plug, count);
            RunDays(pothos.DaysPerStage[1] + 0.5);
            nursery.Glasshouse.TryPotOn(coord);
            RunDays(pothos.DaysPerStage[2] + 0.5);
            var slot = nursery.Glasshouse.GetSlot(coord);
            Assert.That(slot.Tray.IsReadyToSell, Is.True);
            return slot;
        }

        // ---- Tiers ----

        [Test]
        public void WithoutTiers_NothingIsGated()
        {
            var nursery = CreateNursery(withTiers: false);

            Assert.That(nursery.Tiers.IsGating, Is.False);
            Assert.That(Count(nursery, SalesChannel.Supermarket), Is.EqualTo(settings.SupermarketOrders));
            Assert.That(nursery.Supplier.IsUnlocked(snake, StockKind.Seed), Is.True);
            Assert.That(nursery.Upgrades.TryBuy(van), Is.EqualTo(UpgradePurchase.Bought));
        }

        [Test]
        public void ANewNursery_StartsAtTheLowestTier_WithHigherSpeciesUpgradesAndSupermarketsShut()
        {
            var nursery = CreateNursery();

            Assert.That(nursery.Tiers.Current, Is.SameAs(hobby));
            Assert.That(nursery.Tiers.Next, Is.SameAs(market));
            Assert.That(Count(nursery, SalesChannel.Supermarket), Is.EqualTo(0));
            Assert.That(Count(nursery, SalesChannel.IndependentBuyer), Is.EqualTo(settings.LocalShopOrders));
            Assert.That(nursery.Orders.Orders.All(o => o.Species == pothos), Is.True, "Orders only for species the nursery can grow.");

            Assert.That(nursery.Supplier.IsUnlocked(snake, StockKind.Seed), Is.False);
            Assert.That(nursery.Glasshouse.TryStartTray(new SlotCoord(3, 2), snake, PropagationSource.Seed), Is.EqualTo(SlotActionResult.NotUnlocked));
            Assert.That(nursery.Upgrades.TryBuy(van), Is.EqualTo(UpgradePurchase.Locked));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(100_000));
        }

        [Test]
        public void MeetingEveryRequirement_PromotesAtTheNextDawn_AndOpensWhatTheTierUnlocks()
        {
            var nursery = CreateNursery();
            ITierDefinition promoted = null;
            nursery.Tiers.Promoted += tier => promoted = tier;

            nursery.Reputation.Change(ReputationTrack.Customer, 3);
            RunDays(1);
            Assert.That(promoted, Is.Null, "Still needs insulation or a screen.");

            nursery.Upgrades.TryBuy(insulation);
            RunDays(1);
            Assert.That(promoted, Is.SameAs(market));
            Assert.That(nursery.Tiers.Current, Is.SameAs(market));
            Assert.That(nursery.Tiers.Next, Is.Null);

            Assert.That(nursery.Supplier.IsUnlocked(snake, StockKind.Seed), Is.True);
            Assert.That(nursery.Upgrades.TryBuy(van), Is.EqualTo(UpgradePurchase.Bought));

            RunDays(7);
            Assert.That(Count(nursery, SalesChannel.Supermarket), Is.EqualTo(settings.SupermarketOrders), "Supermarkets post from the next Monday.");

            nursery.Reputation.Change(ReputationTrack.Customer, -3);
            RunDays(1);
            Assert.That(nursery.Tiers.Current, Is.SameAs(market), "A tier once reached is never lost.");
        }

        [Test]
        public void Reach_SetsTheTierDirectly_WithoutAPromotion()
        {
            var nursery = CreateNursery();
            var promoted = 0;
            nursery.Tiers.Promoted += _ => promoted++;

            nursery.Tiers.Reach(market.Number);

            Assert.That(nursery.Tiers.Current, Is.SameAs(market));
            Assert.That(nursery.Supplier.IsTierAllowed(snake), Is.True);
            Assert.That(promoted, Is.Zero);
            Assert.That(() => nursery.Tiers.Reach(99), Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }

        [Test]
        public void Requirements_ReportProgress()
        {
            var nursery = CreateNursery();
            settings.BenchWidth = 2;

            var reputation = new ReputationAtLeast(ReputationTrack.Independent, 5);
            nursery.Reputation.Change(ReputationTrack.Independent, 2);
            Assert.That(reputation.Current(nursery), Is.EqualTo(2));
            Assert.That(reputation.IsMet(nursery), Is.False);

            var slots = new BenchSlotsAtLeast(12);
            Assert.That(slots.Current(nursery), Is.EqualTo(12), "The fake settings own the whole bench.");
            Assert.That(slots.IsMet(nursery), Is.True);

            var sales = new LifetimeSalesAtLeast(5000);
            nursery.Wallet.Earn(3000, MoneyReason.Sales);
            nursery.Wallet.Earn(9999, MoneyReason.Other);
            Assert.That(sales.Current(nursery), Is.EqualTo(3000));

            var upgrade = new OwnsUpgrade(new[] { "screen", "insulation" });
            Assert.That(upgrade.IsMet(nursery), Is.False);
            nursery.Upgrades.TryBuy(insulation);
            Assert.That(upgrade.IsMet(nursery), Is.True);
        }

        // ---- Reputation ----

        [Test]
        public void SupplierReputation_RisesWithPurchasesAndPaidWeeks_AndFallsWhileOverdrawn()
        {
            settings.SupplierPerPurchase = 1;
            settings.SupplierPerWeek = 2;
            settings.SupplierLostPerWeek = 3;
            var nursery = CreateNursery();

            nursery.Glasshouse.TryStartTray(new SlotCoord(3, 2), pothos, PropagationSource.Seed);
            Assert.That(nursery.Reputation[ReputationTrack.Supplier], Is.EqualTo(1));

            RunDays(7.1);
            Assert.That(nursery.Reputation[ReputationTrack.Supplier], Is.EqualTo(3));

            nursery.Wallet.Charge(nursery.Wallet.Money + 100, MoneyReason.Other);
            RunDays(7);
            Assert.That(nursery.Reputation[ReputationTrack.Supplier], Is.EqualTo(0));
        }

        // ---- Weekly market ----

        [Test]
        public void Market_SellsReadyPlantsAtLocalShopPrices_UpToItsWeeklyAllowance_ForCustomerReputation()
        {
            settings.MarketPlants = 6;
            settings.MarketGain = 2;
            var nursery = CreateNursery(withTiers: false);
            var slot = ReadyTray(nursery, new SlotCoord(3, 2), 4);
            var second = ReadyTray(nursery, new SlotCoord(2, 2), 4);
            var money = nursery.Wallet.Money;
            var allowance = nursery.Market.PlantsLeft;
            Assume.That(allowance, Is.EqualTo(6));

            // 3 plants at £1 base x 1 (1 star at fake multiplier... stars vary) x 2 (local shop multiplier).
            var expected = nursery.Market.PriceFor(slot.Tray, 3);
            Assert.That(nursery.Market.TrySell(slot.Coord, 3), Is.EqualTo(3));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(money + expected));
            Assert.That(slot.Tray.Count, Is.EqualTo(1));
            Assert.That(nursery.Reputation[ReputationTrack.Customer], Is.EqualTo(6));
            Assert.That(nursery.LifetimeSales, Is.GreaterThanOrEqualTo(expected));

            Assert.That(nursery.Market.TrySell(second.Coord, 4), Is.EqualTo(3), "Only 3 more this week.");
            Assert.That(nursery.Market.PlantsLeft, Is.EqualTo(0));
            Assert.That(nursery.Market.TrySell(slot.Coord, 1), Is.EqualTo(0));
        }

        [Test]
        public void Market_PricesAtTheLocalShopRateForTheTraysStars()
        {
            var nursery = CreateNursery(withTiers: false);
            var slot = ReadyTray(nursery, new SlotCoord(3, 2), 4);
            var stars = slot.Tray.QualityStars;

            var perPlant = pothos.Base * settings.QualityMultipliers[stars - 1] * settings.ChannelMultipliers[(int)SalesChannel.IndependentBuyer];
            Assert.That(nursery.Market.PriceFor(slot.Tray, 4), Is.EqualTo(Pricing.RoundToPounds(4 * perPlant)));
        }

        [Test]
        public void Market_AllowanceComesBackOnSaturday_AndRefusesTraysThatArentReady()
        {
            settings.MarketPlants = 2;
            var nursery = CreateNursery(withTiers: false);
            var slot = ReadyTray(nursery, new SlotCoord(3, 2), 4);
            nursery.Glasshouse.TryPlaceFreeTray(new SlotCoord(2, 2), pothos, PropagationSource.Plug, 4);
            Assert.That(nursery.Market.TrySell(new SlotCoord(2, 2), 1), Is.EqualTo(0), "Young plants aren't for sale.");

            nursery.Market.TrySell(slot.Coord, 2);
            Assert.That(nursery.Market.PlantsLeft, Is.EqualTo(0));

            while (nursery.Calendar.Weekday != Weekday.Saturday)
                RunDays(1);
            Assert.That(nursery.Market.PlantsLeft, Is.EqualTo(2));
        }
    }
}
