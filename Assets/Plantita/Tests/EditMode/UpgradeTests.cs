using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;
using Plantita.Sim.Timing;
using Plantita.Sim.Upgrades;
using static Plantita.Tests.EditMode.FakeUpgrade;

namespace Plantita.Tests.EditMode
{
    public class UpgradeTests
    {
        private Simulation sim;
        private FakeEconomySettings settings;
        private FakeClimateSettings climate;
        private FakeSpecies pothos;

        private FakeUpgrade insulation;
        private FakeUpgrade boilerless;
        private FakeUpgrade heatMats;
        private FakeUpgrade growLights;
        private FakeUpgrade vents;
        private FakeUpgrade drip;
        private FakeUpgrade hand;
        private FakeUpgrade van;
        private FakeUpgrade tariff;

        [SetUp]
        public void CreateUpgrades()
        {
            sim = new Simulation();
            pothos = new FakeSpecies { Name = "Pothos", Base = 100 };
            settings = new FakeEconomySettings { Money = 1_000_000, DayLength = 3, Starter = pothos, HeatTarget = 15 };
            climate = new FakeClimateSettings { Temperature = _ => 5, Daylight = _ => 0.5 };

            insulation = new FakeUpgrade("insulation", UpgradeScope.Nursery, 30_000,
                Mod(UpgradeEffect.HeatLoss, 0.8), Mod(UpgradeEffect.Light, 0.9));
            boilerless = new FakeUpgrade("screen", UpgradeScope.Nursery, 1000, Mod(UpgradeEffect.HeatLoss, 0.5));
            heatMats = new FakeUpgrade("heat-mats", UpgradeScope.Bench, 25_000, Mod(UpgradeEffect.Warmth, 4)) { EnergyPerSlotPerDay = 0.5 };
            growLights = new FakeUpgrade("grow-lights", UpgradeScope.Bench, 60_000, Mod(UpgradeEffect.LightFloor, 0.7)) { EnergyPerSlotPerDay = 1 };
            vents = new FakeUpgrade("vents", UpgradeScope.Nursery, 1000, Mod(UpgradeEffect.CoolingLimit, 26), Mod(UpgradeEffect.Drying, 0.8));
            drip = new FakeUpgrade("drip", UpgradeScope.Bench, 1000, Mod(UpgradeEffect.AutoWater));
            hand = new FakeUpgrade("hand", UpgradeScope.Nursery, 0, Mod(UpgradeEffect.AutoWater)) { WeeklyCost = 2500 };
            van = new FakeUpgrade("van", UpgradeScope.Nursery, 1000, Mod(UpgradeEffect.LocalShopOrders, 2));
            tariff = new FakeUpgrade("tariff", UpgradeScope.Nursery, 0, Mod(UpgradeEffect.FixedEnergyPrice)) { WeeklyCost = 500 };
        }

        private Nursery CreateNursery(int width = 4, int depth = 3) =>
            new Nursery(sim, width, depth, settings, climate, new ISpeciesDefinition[] { pothos }, seed: 1,
                new IUpgradeDefinition[] { insulation, boilerless, heatMats, growLights, vents, drip, hand, van, tariff });

        private void RunDays(double days) => sim.Clock.RunTicks((int)(days * settings.DayLength * SimClock.TicksPerSecond));

        private static BenchSlot Planted(Nursery nursery, SlotCoord coord)
        {
            nursery.Glasshouse.TryPlaceFreeTray(coord, PothosOf(nursery), PropagationSource.Plug, 4);
            return nursery.Glasshouse.GetSlot(coord);
        }

        private static ISpeciesDefinition PothosOf(Nursery nursery) => nursery.Supplier.Catalogue[0];

        // ---- Buying ----

        [Test]
        public void Buying_PaysForIt_OnceOnly_AndRefusesWhatCantBeAfforded()
        {
            var nursery = CreateNursery();

            Assert.That(nursery.Upgrades.TryBuy(insulation), Is.EqualTo(UpgradePurchase.Bought));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(970_000));
            Assert.That(nursery.Upgrades.Owns(insulation), Is.True);
            Assert.That(nursery.Upgrades.Owns("insulation"), Is.True);
            Assert.That(nursery.Upgrades.TryBuy(insulation), Is.EqualTo(UpgradePurchase.AlreadyOwned));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(970_000));

            nursery.Wallet.TrySpend(969_000);
            Assert.That(nursery.Upgrades.TryFit(heatMats, 0), Is.EqualTo(UpgradePurchase.NotEnoughMoney));
            Assert.That(nursery.Upgrades.Owns(heatMats), Is.False);
        }

        [Test]
        public void BenchUpgrades_AreFittedPerBench_AndNurseryOnesBoughtWhole()
        {
            var nursery = CreateNursery();
            Assert.That(nursery.Upgrades.TryBuy(heatMats), Is.EqualTo(UpgradePurchase.NotAvailable));
            Assert.That(nursery.Upgrades.TryFit(insulation, 0), Is.EqualTo(UpgradePurchase.NotAvailable));

            Assert.That(nursery.Upgrades.TryFit(heatMats, 1), Is.EqualTo(UpgradePurchase.Bought));
            Assert.That(nursery.Upgrades.TryFit(heatMats, 1), Is.EqualTo(UpgradePurchase.AlreadyOwned));
            Assert.That(nursery.Upgrades.TryFit(heatMats, 2), Is.EqualTo(UpgradePurchase.Bought));
            Assert.That(nursery.Upgrades.IsFitted(heatMats, 0), Is.False);
            Assert.That(nursery.Upgrades.IsFitted(heatMats, 1), Is.True);
            Assert.That(nursery.Wallet.Money, Is.EqualTo(950_000));
        }

        [Test]
        public void UpgradePurchases_AppearInTheWeeksAccounts()
        {
            var nursery = CreateNursery();
            nursery.Upgrades.TryBuy(insulation);

            RunDays(7.1);

            Assert.That(nursery.LastWeek[MoneyReason.Upgrades], Is.EqualTo(-30_000));
        }

        // ---- Conditions on the benches ----

        [Test]
        public void HeatMats_WarmOnlyTheirBench()
        {
            var nursery = CreateNursery();
            var front = Planted(nursery, new SlotCoord(3, 0));
            var middle = Planted(nursery, new SlotCoord(3, 1));
            nursery.Upgrades.TryFit(heatMats, 1);

            RunDays(1);

            Assert.That(front.Needs.Conditions.Temperature, Is.EqualTo(15).Within(1e-9));
            Assert.That(middle.Needs.Conditions.Temperature, Is.EqualTo(19).Within(1e-9));
        }

        [Test]
        public void GrowLights_TopUpLightToTheirFloor_AndInsulationShadesALittle()
        {
            var nursery = CreateNursery();
            var plain = Planted(nursery, new SlotCoord(3, 0));
            var lit = Planted(nursery, new SlotCoord(3, 1));
            nursery.Upgrades.TryBuy(insulation);
            nursery.Upgrades.TryFit(growLights, 1);

            RunDays(1);

            Assert.That(plain.Needs.Conditions.Light, Is.EqualTo(0.45).Within(1e-9), "Half daylight, 10% lost to the insulation.");
            Assert.That(lit.Needs.Conditions.Light, Is.EqualTo(0.7).Within(1e-9));
        }

        [Test]
        public void Vents_CapTheHeat_AndSlowDrying()
        {
            climate.Temperature = _ => 35;
            var nursery = CreateNursery();
            var slot = Planted(nursery, new SlotCoord(3, 0));
            nursery.Upgrades.TryBuy(vents);

            RunDays(1);

            Assert.That(slot.Needs.Conditions.Temperature, Is.EqualTo(26));
            Assert.That(slot.Needs.Conditions.DryingRate, Is.EqualTo(0.8).Within(1e-9));
        }

        [Test]
        public void DripIrrigation_WatersThirstyTraysOnItsBench_AndChargesForTheWater()
        {
            settings.WaterCost = 10;
            pothos.WaterInterval = 2;
            pothos.AlwaysHappyWithWater = false;
            var nursery = CreateNursery();
            var watered = Planted(nursery, new SlotCoord(3, 1));
            var dry = Planted(nursery, new SlotCoord(3, 2));
            nursery.Upgrades.TryFit(drip, 1);

            RunDays(6);

            Assert.That(watered.Needs.IsDry, Is.False);
            Assert.That(dry.Needs.IsDry, Is.True);
            Assert.That(nursery.Costs.WaterThisWeek, Is.GreaterThan(0));
        }

        [Test]
        public void NurseryHand_WatersEverything_ForAWeeklyWage_UntilLetGo()
        {
            pothos.WaterInterval = 2;
            pothos.AlwaysHappyWithWater = false;
            var nursery = CreateNursery();
            var slot = Planted(nursery, new SlotCoord(3, 2));
            nursery.Upgrades.TryBuy(hand);

            RunDays(7.1);
            Assert.That(slot.Needs.IsDry, Is.False);
            Assert.That(nursery.LastWeek[MoneyReason.UpgradeRunning], Is.EqualTo(-2500));

            Assert.That(nursery.Upgrades.TryEnd(hand), Is.True);
            Assert.That(nursery.Upgrades.TryEnd(insulation), Is.False, "Only upgrades with a weekly cost can be ended.");
            RunDays(7);
            Assert.That(nursery.LastWeek[MoneyReason.UpgradeRunning], Is.EqualTo(0));
            Assert.That(slot.Needs.IsDry, Is.True);
        }

        // ---- Energy ----

        [Test]
        public void Insulation_CutsTheHeatingEnergy_AndEquipmentAddsItsOwn()
        {
            settings.HeatLoss = 1;
            settings.BenchWidth = 2;
            settings.BenchDepth = 2;
            settings.EnergyPrice = _ => 10;
            climate.Daylight = _ => 0;
            var nursery = CreateNursery();

            // 10 °C over 4 owned slots at 1 kWh is 40 kWh, at 10p is £4 a day.
            Assert.That(nursery.Costs.HeatingPerDay(5, 0), Is.EqualTo(400).Within(1e-9));

            nursery.Upgrades.TryBuy(insulation);
            nursery.Upgrades.TryBuy(boilerless);
            Assert.That(nursery.Costs.HeatingPerDay(5, 0), Is.EqualTo(160).Within(1e-9), "0.8 x 0.5 of the heat.");

            // Heat mats on bench 0 cover its 2 owned slots at 0.5 kWh each; lights on bench 1 run in the dark at 1 kWh each.
            nursery.Upgrades.TryFit(heatMats, 0);
            nursery.Upgrades.TryFit(growLights, 1);
            Assert.That(nursery.Costs.HeatingPerDay(5, 0), Is.EqualTo(160 + 10 + 20).Within(1e-9));
            Assert.That(nursery.Costs.HeatingPerDay(15, 1), Is.EqualTo(10).Within(1e-9),
                "On a warm sunny day the heating rests and the grow lights switch off; the mats keep running.");
        }

        [Test]
        public void FixedTariff_PaysTheBasePrice_ThroughAPriceRise()
        {
            settings.ShockMultiplier = 2;
            var nursery = CreateNursery();
            nursery.Energy.StartPriceRise(4);
            Assert.That(nursery.Energy.Price, Is.EqualTo(20).Within(1e-9));

            nursery.Upgrades.TryBuy(tariff);

            Assert.That(nursery.Energy.Price, Is.EqualTo(10).Within(1e-9));
            Assert.That(nursery.Energy.MarketPrice, Is.EqualTo(20).Within(1e-9));
        }

        // ---- Sales ----

        [Test]
        public void Van_BringsMoreLocalShopOrders()
        {
            settings.LocalShopOrders = 1;
            var nursery = CreateNursery();
            nursery.Upgrades.TryBuy(van);

            RunDays(7.1);

            var local = 0;
            foreach (var _ in nursery.Orders.OrdersFrom(SalesChannel.IndependentBuyer))
                local++;
            Assert.That(local, Is.EqualTo(3));
        }
    }
}
