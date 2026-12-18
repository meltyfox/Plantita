using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class BenchSlotOwnershipTests
    {
        private FakeSpecies pothos;
        private FakeEconomySettings settings;
        private Nursery nursery;

        [SetUp]
        public void CreateNursery()
        {
            pothos = new FakeSpecies { Name = "Pothos" };
            settings = new FakeEconomySettings { Money = 20_000, Starter = pothos, BenchWidth = 2, BenchDepth = 2 };
            nursery = new Nursery(new Simulation(), 4, 3, settings, new FakeClimateSettings(), new ISpeciesDefinition[] { pothos }, seed: 1);
        }

        private Glasshouse Glasshouse => nursery.Glasshouse;

        [Test]
        public void NewNursery_OwnsOnlyTheStartingBlock_WithTheStarterKitInIt()
        {
            var owned = Glasshouse.Slots.Where(s => s.IsOwned).Select(s => s.Coord);
            Assert.That(owned, Is.EquivalentTo(new[] { new SlotCoord(0, 0), new SlotCoord(1, 0), new SlotCoord(0, 1), new SlotCoord(1, 1) }));
            Assert.That(Glasshouse.Slots.Where(s => !s.IsEmpty).All(s => s.IsOwned), Is.True);
            Assert.That(Glasshouse.CountEmptySlots(), Is.EqualTo(2), "Four owned, two taken by the starter mother and tray.");
        }

        [Test]
        public void UnownedSlots_TakeNoPlants_AndAreNeverPickedAsFreeSlots()
        {
            var unowned = new SlotCoord(3, 2);
            nursery.Unlocks.RecordGrown(pothos, GrowthStage.Liner);

            Assert.That(Glasshouse.TryStartTray(unowned, pothos, PropagationSource.Plug), Is.EqualTo(SlotActionResult.SlotNotOwned));
            Assert.That(Glasshouse.TryPlaceMotherPlant(unowned, pothos), Is.EqualTo(SlotActionResult.SlotNotOwned));
            Assert.That(Glasshouse.TryPlaceFreeTray(unowned, pothos, PropagationSource.Plug, 4), Is.False, "Free plants need an owned slot too.");
            Assert.That(Glasshouse.FindNearestEmptySlots(unowned, 12).All(s => s.IsOwned), Is.True);
            Assert.That(nursery.Wallet.Money, Is.EqualTo(20_000), "Nothing is charged for a slot it can't use.");
        }

        [Test]
        public void BuyingBenchSlots_ChargesFiftyPounds_ThenThirtyPercentMoreEachTime()
        {
            var bought = new List<SlotCoord>();
            Glasshouse.SlotOwnershipChanged += slot => bought.Add(slot.Coord);

            Assert.That(nursery.NextBenchSlotPrice, Is.EqualTo(5000));
            Assert.That(nursery.TryBuyBenchSlot(new SlotCoord(3, 2)), Is.EqualTo(SlotActionResult.SlotBought));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(15_000));
            Assert.That(nursery.NextBenchSlotPrice, Is.EqualTo(6500));

            Assert.That(nursery.TryBuyBenchSlot(new SlotCoord(2, 0)), Is.EqualTo(SlotActionResult.SlotBought));
            Assert.That(nursery.NextBenchSlotPrice, Is.EqualTo(8500), "£84.50 rounds to £85.");
            Assert.That(bought, Is.EqualTo(new[] { new SlotCoord(3, 2), new SlotCoord(2, 0) }));

            Assert.That(Glasshouse.TryStartTray(new SlotCoord(3, 2), pothos, PropagationSource.Seed), Is.EqualTo(SlotActionResult.TrayStarted));
        }

        [Test]
        public void BuyingABenchSlot_IsRefused_WhenOwnedAlready_OrUnaffordable()
        {
            Assert.That(nursery.TryBuyBenchSlot(new SlotCoord(0, 0)), Is.EqualTo(SlotActionResult.NotAvailable));
            Assert.That(nursery.TryBuyBenchSlot(new SlotCoord(9, 9)), Is.EqualTo(SlotActionResult.OutOfBounds));

            nursery.Wallet.TrySpend(nursery.Wallet.Money - 4999);
            Assert.That(nursery.TryBuyBenchSlot(new SlotCoord(3, 2)), Is.EqualTo(SlotActionResult.NotEnoughMoney));
            Assert.That(Glasshouse.GetSlot(new SlotCoord(3, 2)).IsOwned, Is.False);
            Assert.That(nursery.Wallet.Money, Is.EqualTo(4999));
        }

        [Test]
        public void HasBenchSlotsToBuy_IsFalse_OnceTheWholeBenchIsOwned()
        {
            Assert.That(nursery.HasBenchSlotsToBuy, Is.True);
            nursery.Wallet.Earn(1_000_000);
            foreach (var slot in Glasshouse.Slots.Where(s => !s.IsOwned).ToList())
                Assert.That(nursery.TryBuyBenchSlot(slot.Coord), Is.EqualTo(SlotActionResult.SlotBought));
            Assert.That(nursery.HasBenchSlotsToBuy, Is.False);
        }
    }
}
