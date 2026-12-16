using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Sim.Economy;
using Plantita.Sim.Orders;
using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    public class OrderTests
    {
        private FakeEconomySettings settings;
        private FakeSpecies fern;
        private FakeSpecies cactus;
        private List<ISpeciesDefinition> available;
        private int reputation;

        [SetUp]
        public void CreateFixtures()
        {
            settings = new FakeEconomySettings();
            fern = new FakeSpecies { Name = "Fern", Sell = 10 };
            cactus = new FakeSpecies { Name = "Cactus", Sell = 20 };
            available = new List<ISpeciesDefinition> { fern, cactus };
            reputation = 0;
        }

        private OrderBoard CreateBoard(int seed = 1) =>
            new OrderBoard(settings, new OrderGenerator(settings, seed), () => available, () => reputation);

        private static string Describe(Order o) => $"{o.Species.DisplayName} x{o.Quantity} {o.MinStars}* ${o.Reward} {o.DeadlineSeconds}s";

        [Test]
        public void Generator_WithTheSameSeed_MakesTheSameOrders()
        {
            var first = new OrderGenerator(settings, 42);
            var second = new OrderGenerator(settings, 42);

            var a = Enumerable.Range(0, 20).Select(_ => Describe(first.Create(available, 0))).ToList();
            var b = Enumerable.Range(0, 20).Select(_ => Describe(second.Create(available, 0))).ToList();

            Assert.That(a, Is.EqualTo(b));
        }

        [Test]
        public void Generator_OnlyOrdersAvailableSpecies_WithinQuantityAndStarLimits()
        {
            var generator = new OrderGenerator(settings, 7);
            available.Remove(cactus);

            for (var i = 0; i < 200; i++)
            {
                var order = generator.Create(available, 0);
                Assert.That(order.Species, Is.SameAs(fern));
                Assert.That(order.Quantity, Is.InRange(1, settings.BaseQuantity));
                Assert.That(order.MinStars, Is.InRange(HarvestQuality.MinStars, HarvestQuality.MaxStars));
            }
        }

        [Test]
        public void Generator_RewardAndDeadline_FollowTheSettingsFormulas()
        {
            var order = new OrderGenerator(settings, 3).Create(available, 0);
            var species = (FakeSpecies)order.Species;

            // Sell price x quantity x quality multiplier for the minimum stars x reward multiplier.
            var expectedReward = species.Sell * order.Quantity * settings.QualityMultipliers[order.MinStars - 1] * settings.RewardMultiplier;
            Assert.That(order.Reward, Is.EqualTo((int)expectedReward));
            // FakeSpecies grows in 10 + 20 + 30 sim seconds; deadline is that x1 plus 20 padding.
            Assert.That(order.DeadlineSeconds, Is.EqualTo(80).Within(1e-9));
        }

        [TestCase(0, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 3)]
        [TestCase(12, 4)]
        public void HigherReputation_AllowsBiggerOrders(int rep, int expectedMax)
        {
            Assert.That(new OrderGenerator(settings, 1).MaxQuantityFor(rep), Is.EqualTo(expectedMax));
        }

        [Test]
        public void Board_PostsTheFirstOrderAtOnce_ThenOneEachInterval_UpToTheLimit()
        {
            var board = CreateBoard();

            board.Advance(0.25);
            Assert.That(board.OpenOrders.Count, Is.EqualTo(1));

            board.Advance(9.5);
            Assert.That(board.OpenOrders.Count, Is.EqualTo(1));
            board.Advance(0.5);
            Assert.That(board.OpenOrders.Count, Is.EqualTo(2));

            for (var i = 0; i < 100; i++)
                board.Advance(1);
            Assert.That(board.OpenOrders.Count, Is.LessThanOrEqualTo(settings.MaxOrders));
        }

        [Test]
        public void Board_WithNoAvailableSpecies_PostsNothing()
        {
            available.Clear();
            var board = CreateBoard();

            board.Advance(100);

            Assert.That(board.OpenOrders, Is.Empty);
        }

        [Test]
        public void OrderPastItsDeadline_Expires_AndLeavesTheBoard()
        {
            settings.MaxOrders = 1;
            var board = CreateBoard();
            var expired = new List<Order>();
            board.OrderExpired += expired.Add;
            board.Advance(0.25);
            var order = board.OpenOrders[0];

            board.Advance(order.DeadlineSeconds);

            Assert.That(expired, Is.EqualTo(new[] { order }));
            Assert.That(board.OpenOrders, Has.No.Member(order));
        }

        [Test]
        public void Delivery_GoesToTheBestPayingOrderThatAcceptsIt()
        {
            settings.MaxOrders = 10;
            available.Remove(cactus);
            var board = CreateBoard(seed: 5);
            // Six intervals posts six orders, well inside the 80 s deadline so none expire first.
            for (var i = 0; i < 6; i++)
                board.Advance(settings.OrderInterval);

            var accepting = board.OpenOrders.Where(o => o.Accepts(fern, 3)).ToList();
            Assume.That(accepting.Count, Is.GreaterThan(1), "Seed should give several fern orders.");
            var bestReward = accepting.Max(o => o.Reward);

            var chosen = board.Deliver(fern, 3);

            Assert.That(chosen.Reward, Is.EqualTo(bestReward));
        }

        [Test]
        public void Delivery_BelowTheMinimumStars_OrOfAnotherSpecies_IsRefused()
        {
            var order = new Order(1, fern, 1, minStars: 2, reward: 30, deadlineSeconds: 50);

            Assert.That(order.Accepts(fern, 1), Is.False);
            Assert.That(order.Accepts(cactus, 3), Is.False);
            Assert.That(order.Accepts(fern, 2), Is.True);
        }

        [Test]
        public void DeliveringTheLastPlant_FillsTheOrder_AndRemovesIt()
        {
            settings.MaxOrders = 1;
            available.Remove(cactus);
            var board = CreateBoard();
            board.Advance(0.25);
            var order = board.OpenOrders[0];
            var filled = new List<Order>();
            var progressed = new List<Order>();
            board.OrderFilled += filled.Add;
            board.OrderProgressed += progressed.Add;

            for (var i = 0; i < order.Quantity; i++)
                Assert.That(board.Deliver(fern, 3), Is.SameAs(order));

            Assert.That(progressed.Count, Is.EqualTo(order.Quantity - 1));
            Assert.That(filled, Is.EqualTo(new[] { order }));
            Assert.That(board.OpenOrders, Is.Empty);
            Assert.That(board.Deliver(fern, 3), Is.Null, "Nothing left to deliver to.");
        }
    }
}
