using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;

namespace Plantita.Tests.EditMode
{
    public class ContractTests
    {
        private FakeEconomySettings settings;
        private FakeSpecies fern;
        private int reputation;
        private ContractBoard board;

        [SetUp]
        public void CreateBoard()
        {
            settings = new FakeEconomySettings();
            fern = new FakeSpecies { Name = "Fern", Base = 100 };
            reputation = 0;
            board = NewBoard(seed: 1);
        }

        private ContractBoard NewBoard(int seed) =>
            new ContractBoard(settings, new ContractGenerator(settings, seed), () => new ISpeciesDefinition[] { fern }, () => reputation);

        private Contract AcceptFirstOffer()
        {
            board.StartDay();
            var offer = board.Offers[0];
            Assert.That(board.TryAccept(offer), Is.True);
            return offer;
        }

        private void StartDays(int count)
        {
            for (var i = 0; i < count; i++)
                board.StartDay();
        }

        [Test]
        public void Generator_IsRepeatableForTheSameSeed()
        {
            string Describe(Contract c) => $"{c.PlantsPerDelivery} {c.MinStars} {c.TotalDeliveries} {c.PricePerPlant}";
            var a = new ContractGenerator(settings, 42);
            var b = new ContractGenerator(settings, 42);
            var species = new ISpeciesDefinition[] { fern };

            for (var i = 0; i < 5; i++)
                Assert.That(Describe(a.Create(species, 0)), Is.EqualTo(Describe(b.Create(species, 0))));
        }

        [Test]
        public void Generator_PricesAtTheSupermarketRate_ForTheMinimumQuality()
        {
            var contract = new ContractGenerator(settings, 3).Create(new ISpeciesDefinition[] { fern }, 0);

            var expected = (int)(100 * settings.QualityMultipliers[contract.MinStars - 1] * settings.ChannelMultipliers[0]);
            Assert.That(contract.PricePerPlant, Is.EqualTo(expected));
        }

        [Test]
        public void Generator_AsksForMorePlants_AsReputationGrows()
        {
            var generator = new ContractGenerator(settings, 0);

            Assert.That(generator.MaxPlantsPerDeliveryFor(0), Is.EqualTo(10));
            Assert.That(generator.MaxPlantsPerDeliveryFor(15), Is.EqualTo(25));
        }

        [Test]
        public void FirstOffer_ArrivesOnTheFirstMorning_ThenOneEveryIntervalWhileThereIsRoom()
        {
            board.StartDay();
            Assert.That(board.Offers, Has.Count.EqualTo(1));

            StartDays(2);
            Assert.That(board.Offers, Has.Count.EqualTo(1));

            StartDays(1);
            Assert.That(board.Offers, Has.Count.EqualTo(2));

            StartDays(2);
            Assert.That(board.Offers, Has.Count.EqualTo(1), "The first offer is withdrawn after five days.");
        }

        [Test]
        public void Accepting_MovesTheOfferToActive_UpToTheLimit()
        {
            settings.MaxActive = 1;
            settings.OfferInterval = 1;
            StartDays(2);

            Assert.That(board.TryAccept(board.Offers[0]), Is.True);
            Assert.That(board.TryAccept(board.Offers[0]), Is.False);
            Assert.That(board.Active, Has.Count.EqualTo(1));
        }

        [Test]
        public void Delivering_TakesOnlyWhatThisPeriodStillWants()
        {
            var contract = AcceptFirstOffer();
            var wanted = contract.PlantsPerDelivery;

            Assert.That(board.Deliver(contract, fern, 3, wanted + 5), Is.EqualTo(wanted));
            Assert.That(contract.StillWantedThisPeriod, Is.EqualTo(0));
            Assert.That(board.FindBestContractFor(fern, 3), Is.Null);
        }

        [Test]
        public void Delivering_BelowTheMinimumQuality_IsRefused()
        {
            var contract = AcceptFirstOffer();
            if (contract.MinStars == 1)
                Assert.Ignore("This seed's offer accepts every quality.");

            Assert.That(board.Deliver(contract, fern, contract.MinStars - 1, 1), Is.EqualTo(0));
        }

        [Test]
        public void DeliveryFallingDue_ReportsTheShortfall_AndStartsTheNextPeriod()
        {
            var contract = AcceptFirstOffer();
            var dues = new List<DeliveryDue>();
            board.DeliveryFellDue += dues.Add;
            board.Deliver(contract, fern, 3, 4);

            StartDays(7);

            Assert.That(dues, Has.Count.EqualTo(1));
            Assert.That(dues[0].Delivered, Is.EqualTo(4));
            Assert.That(dues[0].Shortfall, Is.EqualTo(contract.PlantsPerDelivery - 4));
            Assert.That(contract.DeliveredThisPeriod, Is.EqualTo(0));
            Assert.That(contract.DaysUntilDue, Is.EqualTo(7));
        }

        [Test]
        public void Contract_Finishes_AfterItsLastDeliveryFallsDue()
        {
            var contract = AcceptFirstOffer();
            var finished = new List<Contract>();
            board.Finished += finished.Add;

            StartDays(7 * contract.TotalDeliveries);

            Assert.That(finished, Is.EqualTo(new[] { contract }));
            Assert.That(board.Active, Is.Empty);
        }
    }

    public class IndependentBuyerTests
    {
        [Test]
        public void WishList_HasOneLinePerSpecies_UpToTheSetting()
        {
            var settings = new FakeEconomySettings { WishLines = 2, MaxPerLine = 5 };
            var buyer = new IndependentBuyer(settings, 1);
            var a = new FakeSpecies { Name = "A" };
            var b = new FakeSpecies { Name = "B" };
            var c = new FakeSpecies { Name = "C" };

            buyer.PostNewWishList(new ISpeciesDefinition[] { a, b, c });

            Assert.That(buyer.WishList, Has.Count.EqualTo(2));
            Assert.That(buyer.WishList[0].Species, Is.Not.SameAs(buyer.WishList[1].Species));
            Assert.That(buyer.WishList, Has.All.Matches<WishListLine>(l => l.Quantity >= 1 && l.Quantity <= 5));
        }

        [Test]
        public void Buying_IsCappedAtWhatTheLineStillWants_AndFillingItRaisesLineFilled()
        {
            var settings = new FakeEconomySettings { WishLines = 1 };
            var buyer = new IndependentBuyer(settings, 1);
            var fern = new FakeSpecies();
            buyer.PostNewWishList(new ISpeciesDefinition[] { fern });
            var line = buyer.WishList[0];
            var filled = new List<WishListLine>();
            buyer.LineFilled += filled.Add;

            Assert.That(buyer.Buy(fern, 3, 100), Is.EqualTo(line.Quantity));
            Assert.That(buyer.Buy(fern, 3, 100), Is.EqualTo(0));
            Assert.That(filled, Is.EqualTo(new[] { line }));
        }

        [Test]
        public void Price_IsTheIndependentMultipleOfTheBasePrice()
        {
            var settings = new FakeEconomySettings();
            var buyer = new IndependentBuyer(settings, 1);

            Assert.That(buyer.PricePerPlant(new FakeSpecies { Base = 100 }, 2), Is.EqualTo(300));
        }
    }
}
