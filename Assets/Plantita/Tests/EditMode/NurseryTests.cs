using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    public class NurseryTests
    {
        private Simulation sim;
        private GreenhouseGrid grid;
        private FakeEconomySettings settings;
        private FakeSpecies fern;
        private FakeSpecies orchid;
        private Nursery nursery;

        [SetUp]
        public void CreateNursery()
        {
            sim = new Simulation();
            grid = new GreenhouseGrid(sim, 3, 2);
            settings = new FakeEconomySettings { Money = 100 };
            fern = new FakeSpecies { Name = "Fern", Seed = 5, Sell = 10 };
            orchid = new FakeSpecies { Name = "Orchid", Seed = 8, Sell = 30, Unlock = 60, StartsUnlocked = false };
            nursery = new Nursery(sim, grid, settings, new ISpeciesDefinition[] { fern, orchid }, orderSeed: 1);
        }

        private void GrowEverythingToMature() => sim.Clock.RunTicks(60 * 4);

        [Test]
        public void NewNursery_StartsWithTheStartingMoney_AndZeroReputation_OnDayOne()
        {
            Assert.That(nursery.Wallet.Money, Is.EqualTo(100));
            Assert.That(nursery.Reputation.Value, Is.EqualTo(0));
            Assert.That(nursery.Day.Day, Is.EqualTo(1));
        }

        [Test]
        public void Planting_ChargesTheSeedCost()
        {
            Assert.That(grid.TryPlant(new PlotCoord(0, 0), fern), Is.EqualTo(PlotActionResult.Planted));

            Assert.That(nursery.Wallet.Money, Is.EqualTo(95));
        }

        [Test]
        public void PlantingWithoutEnoughMoney_FailsAndLeavesThePlotEmpty()
        {
            settings.Money = 4;
            CreateNurseryAgain();

            Assert.That(grid.TryPlant(new PlotCoord(0, 0), fern), Is.EqualTo(PlotActionResult.NotEnoughMoney));
            Assert.That(grid.GetPlot(new PlotCoord(0, 0)).IsEmpty, Is.True);
            Assert.That(nursery.Wallet.Money, Is.EqualTo(4));
        }

        [Test]
        public void TappingAnOccupiedPlot_DoesNotCharge()
        {
            var coord = new PlotCoord(0, 0);
            grid.TryPlant(coord, fern);

            Assert.That(grid.TryPlant(coord, fern), Is.EqualTo(PlotActionResult.PlotOccupied));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(95));
        }

        [Test]
        public void LockedSpecies_CannotBePlanted_UntilUnlockedInTheShop()
        {
            var coord = new PlotCoord(1, 0);
            Assert.That(grid.TryPlant(coord, orchid), Is.EqualTo(PlotActionResult.SpeciesLocked));
            Assert.That(nursery.Shop.GetUnlockedSpecies(), Is.EqualTo(new[] { fern }));

            Assert.That(nursery.Shop.TryUnlock(orchid), Is.EqualTo(UnlockResult.Unlocked));

            Assert.That(nursery.Wallet.Money, Is.EqualTo(40));
            Assert.That(nursery.Shop.TryUnlock(orchid), Is.EqualTo(UnlockResult.AlreadyUnlocked));
            Assert.That(grid.TryPlant(coord, orchid), Is.EqualTo(PlotActionResult.Planted));
        }

        [Test]
        public void UnlockingWithoutEnoughMoney_Fails()
        {
            settings.Money = 59;
            CreateNurseryAgain();

            Assert.That(nursery.Shop.TryUnlock(orchid), Is.EqualTo(UnlockResult.NotEnoughMoney));
            Assert.That(nursery.Shop.IsUnlocked(orchid), Is.False);
            Assert.That(nursery.Wallet.Money, Is.EqualTo(59));
        }

        [Test]
        public void OrdersOnlyAskForUnlockedSpecies_UntilMoreAreUnlocked()
        {
            settings.MaxOrders = 50;
            settings.OrderInterval = 0.25;
            sim.Clock.RunTicks(40);
            Assert.That(nursery.Orders.OpenOrders.Select(o => o.Species), Has.All.SameAs(fern));

            nursery.Shop.TryUnlock(orchid);
            sim.Clock.RunTicks(200);

            Assert.That(nursery.Orders.OpenOrders.Select(o => o.Species), Has.Some.SameAs(orchid));
        }

        [Test]
        public void HarvestWithNoMatchingOrder_SellsLoose_AtTheQualityPrice()
        {
            settings.MaxOrders = 0;
            var sales = new List<HarvestSale>();
            nursery.HarvestSold += sales.Add;
            var coord = new PlotCoord(0, 0);
            grid.TryPlant(coord, fern);
            GrowEverythingToMature();

            grid.TryHarvest(coord, out _);

            // Perfect care gives 3 stars: 10 x 2.
            Assert.That(sales.Single().Order, Is.Null);
            Assert.That(sales.Single().MoneyEarned, Is.EqualTo(20));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(100 - 5 + 20));
        }

        [Test]
        public void HarvestThatCompletesAnOrder_PaysTheReward_AndRaisesReputation()
        {
            settings.MaxOrders = 1;
            settings.BaseQuantity = 1;
            settings.ReputationPerQuantity = 0;
            sim.Clock.RunTicks(1);
            var order = nursery.Orders.OpenOrders.Single();
            var coord = new PlotCoord(0, 0);
            grid.TryPlant(coord, fern);
            GrowEverythingToMature();
            var moneyBefore = nursery.Wallet.Money;

            grid.TryHarvest(coord, out _);

            Assert.That(nursery.Wallet.Money, Is.EqualTo(moneyBefore + order.Reward));
            Assert.That(nursery.Reputation.Value, Is.EqualTo(1));
        }

        [Test]
        public void MissingAnOrder_CostsReputation()
        {
            settings.MaxOrders = 1;
            settings.OrderInterval = 1000;
            nursery.Reputation.Change(3);
            sim.Clock.RunTicks(1);
            var order = nursery.Orders.OpenOrders.Single();

            sim.Clock.RunTicks((int)(order.DeadlineSeconds * 4) + 1);

            Assert.That(nursery.Orders.OpenOrders, Is.Empty);
            Assert.That(nursery.Reputation.Value, Is.EqualTo(2));
        }

        [Test]
        public void SimTicks_AdvanceTheDay()
        {
            sim.Clock.RunTicks((int)(settings.DayLength * 4));

            Assert.That(nursery.Day.Day, Is.EqualTo(2));
        }

        private void CreateNurseryAgain()
        {
            sim = new Simulation();
            grid = new GreenhouseGrid(sim, 3, 2);
            nursery = new Nursery(sim, grid, settings, new ISpeciesDefinition[] { fern, orchid }, orderSeed: 1);
        }
    }
}
