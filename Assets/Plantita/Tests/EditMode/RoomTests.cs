using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Rooms;
using Plantita.Sim.Sales;
using Plantita.Sim.Timing;
using Plantita.Sim.Upgrades;

namespace Plantita.Tests.EditMode
{
    /// <summary>The stock room, the plant shop and moving ready trays between them and the benches.</summary>
    public class RoomTests
    {
        private Simulation sim;
        private FakeEconomySettings settings;
        private FakeSpecies pothos;
        private FakeUpgrade shop;
        private FakeUpgrade shelving;
        private FakeUpgrade advertising;
        private Nursery nursery;

        [SetUp]
        public void Create()
        {
            sim = new Simulation();
            pothos = new FakeSpecies { Name = "Pothos" };
            settings = new FakeEconomySettings { Money = 1_000_000, DayLength = 3, Starter = pothos };
            shop = new FakeUpgrade("plant-shop", UpgradeScope.Nursery, 1000, FakeUpgrade.Mod(UpgradeEffect.PlantShop));
            shelving = new FakeUpgrade("shelving", UpgradeScope.Nursery, 1000, FakeUpgrade.Mod(UpgradeEffect.StockRoomSlots, 4));
            advertising = new FakeUpgrade("advertising", UpgradeScope.Nursery, 0, FakeUpgrade.Mod(UpgradeEffect.ShopFootfall, 2))
                { WeeklyCost = 2500 };
            nursery = new Nursery(sim, 4, 3, settings, new FakeClimateSettings(), new ISpeciesDefinition[] { pothos }, seed: 1,
                new IUpgradeDefinition[] { shop, shelving, advertising });
            nursery.Glasshouse.KeepOwnedBlock(4, 3);
        }

        private void RunDays(double days) => sim.Clock.RunTicks((int)(days * settings.DayLength * SimClock.TicksPerSecond));

        /// <summary>Places a finished tray and grows it, watered, until it's ready to sell.</summary>
        private SlotCoord ReadyTray(int count = 6)
        {
            var slot = nursery.Glasshouse.Slots.First(s => s.IsEmpty && s.IsOwned);
            Assert.That(nursery.Glasshouse.TryPlaceFreeGrownTray(slot.Coord, pothos, GrowthStage.Finished, count, 1), Is.True);
            var tray = slot.Tray;
            for (var day = 0; day < 200 && !tray.IsReadyToSell; day++)
            {
                tray.Water();
                RunDays(1);
            }
            Assert.That(tray.IsReadyToSell, Is.True);
            return slot.Coord;
        }

        private void ClearBoard()
        {
            foreach (var existing in new List<Order>(nursery.Orders.Orders))
                nursery.Orders.Bin(existing);
        }

        // ---- Stock room ----

        [Test]
        public void AReadyTray_MovesToTheStockRoom_FreeingItsSlot_ButAGrowingOneStays()
        {
            var coord = ReadyTray();
            var tray = nursery.Glasshouse.GetSlot(coord).Tray;

            Assert.That(nursery.TryMoveToStockRoom(coord), Is.EqualTo(RoomMove.Moved));
            Assert.That(nursery.Glasshouse.GetSlot(coord).IsEmpty, Is.True);
            Assert.That(nursery.StockRoom.Trays, Has.Member(tray));

            var growing = nursery.Glasshouse.Slots.First(s => s.Tray != null && !s.Tray.IsReadyToSell).Coord;
            Assert.That(nursery.TryMoveToStockRoom(growing), Is.EqualTo(RoomMove.NotReady));
            Assert.That(nursery.TryMoveToStockRoom(coord), Is.EqualTo(RoomMove.NothingToMove));
        }

        [Test]
        public void TheStockRoom_HoldsOnlySoManyTrays_UntilShelvingIsBought()
        {
            for (var i = 0; i < settings.StockSlots; i++)
                Assert.That(nursery.TryMoveToStockRoom(ReadyTray()), Is.EqualTo(RoomMove.Moved));
            var extra = ReadyTray();
            Assert.That(nursery.TryMoveToStockRoom(extra), Is.EqualTo(RoomMove.NoRoom));

            Assert.That(nursery.Upgrades.TryBuy(shelving), Is.EqualTo(UpgradePurchase.Bought));
            Assert.That(nursery.StockRoom.Capacity, Is.EqualTo(settings.StockSlots + 4));
            Assert.That(nursery.TryMoveToStockRoom(extra), Is.EqualTo(RoomMove.Moved));
        }

        [Test]
        public void Orders_FillFromTheStockRoom_AsWellAsTheBenches()
        {
            nursery.TryMoveToStockRoom(ReadyTray(4));
            var onBench = ReadyTray(4);
            ClearBoard();
            var order = new Order(99, SalesChannel.IndependentBuyer, pothos, 6, 1, 3000);
            nursery.Orders.Post(order);

            Assert.That(nursery.CountPlantsFor(order), Is.EqualTo(8));
            Assert.That(nursery.TryFillOrder(order), Is.True);
            var left = nursery.StockRoom.PlantCount + (nursery.Glasshouse.GetSlot(onBench).Tray?.Count ?? 0);
            Assert.That(left, Is.EqualTo(2));
        }

        [Test]
        public void TraysInTheStockRoom_KeepAgeing()
        {
            settings.Prime = 5;
            var coord = ReadyTray();
            var tray = nursery.Glasshouse.GetSlot(coord).Tray;
            nursery.TryMoveToStockRoom(coord);

            RunDays(settings.Prime + 1);
            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Overgrown));
        }

        // ---- Plant shop ----

        [Test]
        public void TheShop_IsClosedUntilBought()
        {
            var coord = ReadyTray();
            Assert.That(nursery.Shop.IsTrading, Is.False);
            Assert.That(nursery.TryMoveToShop(coord), Is.EqualTo(RoomMove.ShopClosed));

            nursery.Upgrades.TryBuy(shop);
            Assert.That(nursery.Shop.IsTrading, Is.True);
            Assert.That(nursery.TryMoveToShop(coord), Is.EqualTo(RoomMove.Moved));
        }

        [Test]
        public void ShopCustomers_BuyOnePlantEach_AtDirectPrices_AndRaiseCustomerReputation()
        {
            nursery.Upgrades.TryBuy(shop);
            settings.CustomersPerDay = 2;
            nursery.TryMoveToShop(ReadyTray(6));
            var tray = nursery.Shop.Shelves.Trays[0];
            var price = nursery.Shop.PriceFor(tray);
            Assert.That(price, Is.EqualTo(Pricing.RoundToPounds(Pricing.PricePerPlant(pothos, tray.QualityStars, SalesChannel.Direct, settings))));
            var money = nursery.Wallet.Balance;
            var reputation = nursery.Reputation[ReputationTrack.Customer];
            var sold = 0;
            nursery.Shop.Sold += (_, _, _) => sold++;

            RunDays(2);

            Assert.That(sold, Is.EqualTo(4), "Two customers a day for two days.");
            Assert.That(nursery.Shop.Shelves.PlantCount, Is.EqualTo(2));
            Assert.That(nursery.Wallet.Balance - money, Is.EqualTo(4 * price));
            Assert.That(nursery.Reputation[ReputationTrack.Customer] - reputation, Is.EqualTo(4 * settings.ShopReputation));
        }

        [Test]
        public void CustomersFindingEmptyShelves_LeaveWithNothing_AndAreCounted()
        {
            var coord = ReadyTray(1);
            nursery.Upgrades.TryBuy(shop);
            settings.CustomersPerDay = 2;
            nursery.TryMoveToShop(coord);

            RunDays(1);
            Assert.That(nursery.Shop.Shelves.Trays, Is.Empty, "The empty tray leaves the shelf.");
            Assert.That(nursery.Shop.SoldThisWeek, Is.EqualTo(1));
            Assert.That(nursery.Shop.MissedThisWeek, Is.EqualTo(1));
        }

        [Test]
        public void Footfall_BuildsUpOverTheFirstWeeks_AndAdvertisingRaisesIt()
        {
            settings.BuildUpWeeks = 4;
            nursery.Upgrades.TryBuy(shop);
            Assert.That(nursery.Shop.FootfallBuildUp, Is.EqualTo(0.25).Within(1e-9));
            var start = nursery.Shop.ExpectedCustomersToday;

            nursery.Upgrades.TryBuy(advertising);
            Assert.That(nursery.Shop.ExpectedCustomersToday, Is.EqualTo(start * 2).Within(1e-9));

            RunDays(Calendar.DaysPerWeek * 4);
            Assert.That(nursery.Shop.FootfallBuildUp, Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void TheShopPaysRentEachWeek_UnlessMothballed_WhichStopsSalesAndResetsFootfall()
        {
            settings.BuildUpWeeks = 4;
            nursery.Upgrades.TryBuy(shop);
            RunDays(Calendar.DaysPerWeek);
            Assert.That(nursery.LastWeek[MoneyReason.ShopRent], Is.EqualTo(-settings.ShopRent));
            Assert.That(nursery.Shop.WeeksTrading, Is.EqualTo(1));

            nursery.Shop.Mothball();
            Assert.That(nursery.Shop.IsTrading, Is.False);
            Assert.That(nursery.Shop.WeeksTrading, Is.Zero);
            nursery.TryMoveToStockRoom(ReadyTray());
            Assert.That(nursery.TryMoveStockToShop(nursery.StockRoom.Trays[0]), Is.EqualTo(RoomMove.ShopClosed));
            RunDays(Calendar.DaysPerWeek);
            Assert.That(nursery.LastWeek[MoneyReason.ShopRent], Is.Zero);

            nursery.Shop.Reopen();
            Assert.That(nursery.Shop.IsTrading, Is.True);
            Assert.That(nursery.Shop.FootfallBuildUp, Is.EqualTo(0.25).Within(1e-9));
        }

        [Test]
        public void Trays_MoveBetweenTheStockRoomAndTheShop()
        {
            nursery.Upgrades.TryBuy(shop);
            settings.CustomersPerDay = 0;
            nursery.TryMoveToStockRoom(ReadyTray());
            var tray = nursery.StockRoom.Trays[0];

            Assert.That(nursery.TryMoveStockToShop(tray), Is.EqualTo(RoomMove.Moved));
            Assert.That(nursery.Shop.Shelves.Trays, Has.Member(tray));
            Assert.That(nursery.StockRoom.Trays, Is.Empty);

            Assert.That(nursery.TryMoveShopToStock(tray), Is.EqualTo(RoomMove.Moved));
            Assert.That(nursery.StockRoom.Trays, Has.Member(tray));
            Assert.That(nursery.TryMoveShopToStock(tray), Is.EqualTo(RoomMove.NothingToMove));
        }

        // ---- Fresh Start ----

        [Test]
        public void StockInTheRooms_KeepsTheNurseryFromBeingBust_AndAFreshStartClearsIt()
        {
            nursery.Upgrades.TryBuy(shop);
            settings.CustomersPerDay = 0;
            nursery.TryMoveToStockRoom(ReadyTray());
            nursery.TryMoveToShop(ReadyTray());
            foreach (var slot in nursery.Glasshouse.Slots.Where(s => !s.IsEmpty).ToList())
                if (slot.Tray != null)
                    nursery.TryMoveToStockRoom(slot.Coord);
            nursery.Glasshouse.ClearAll();
            nursery.Wallet.Charge(nursery.Wallet.Balance + 10_000, MoneyReason.Other);

            Assert.That(nursery.IsBust, Is.False, "Plants in the stock room or shop can still be sold.");

            nursery.FreshStart();
            Assert.That(nursery.StockRoom.Trays, Is.Empty);
            Assert.That(nursery.Shop.Shelves.Trays, Is.Empty);
        }
    }
}
