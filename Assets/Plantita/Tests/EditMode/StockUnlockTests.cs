using System.Linq;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Climate;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    public class StockUnlockTests
    {
        private static FakeSpecies SeedSpecies() => new FakeSpecies { Name = "Seedy" };

        private static FakeSpecies NoSeedSpecies()
        {
            var species = new FakeSpecies { Name = "Cutting only" };
            species.Sources.Remove(PropagationSource.Seed);
            return species;
        }

        [Test]
        public void YoungPlants_OfASpeciesWithASeedStage_UnlockOnceGrownToYoungPlants()
        {
            var unlocks = new StockUnlocks();
            var species = SeedSpecies();

            Assert.That(unlocks.IsUnlocked(species, StockKind.Seed), Is.True);
            Assert.That(unlocks.IsUnlocked(species, StockKind.Plug), Is.False);

            unlocks.RecordGrown(species, GrowthStage.Liner);
            Assert.That(unlocks.IsUnlocked(species, StockKind.Plug), Is.True);
        }

        [Test]
        public void YoungPlants_OfASpeciesWithNoSeedStage_AreOnSaleFromTheStart()
        {
            Assert.That(new StockUnlocks().IsUnlocked(NoSeedSpecies(), StockKind.Plug), Is.True);
        }

        [Test]
        public void MaturePlants_UnlockOnceGrownToFinished_AndOvergrownCountsToo()
        {
            var unlocks = new StockUnlocks();
            var species = NoSeedSpecies();
            var other = NoSeedSpecies();

            unlocks.RecordGrown(species, GrowthStage.Liner);
            Assert.That(unlocks.IsUnlocked(species, StockKind.MotherPlant), Is.False);

            unlocks.RecordGrown(species, GrowthStage.Overgrown);
            Assert.That(unlocks.IsUnlocked(species, StockKind.MotherPlant), Is.True, "Reaching a later stage passes through the earlier ones.");
            Assert.That(unlocks.IsUnlocked(other, StockKind.MotherPlant), Is.False, "Unlocks are per species.");
        }

        [Test]
        public void Grown_IsRaisedOncePerSpeciesAndStage()
        {
            var unlocks = new StockUnlocks();
            var species = SeedSpecies();
            var raised = 0;
            unlocks.Grown += (_, stage) => raised++;

            unlocks.RecordGrown(species, GrowthStage.Liner);
            unlocks.RecordGrown(species, GrowthStage.Liner);

            Assert.That(raised, Is.EqualTo(2), "Propagating and Liner, each once.");
        }

        [Test]
        public void Supplier_RefusesLockedStock_AndTheGlasshouseSaysWhy()
        {
            var unlocks = new StockUnlocks();
            var wallet = new Wallet(1_000_000);
            var species = SeedSpecies();
            var supplier = new Supplier(wallet, new ISpeciesDefinition[] { species }, unlocks);
            var glasshouse = new Glasshouse(2, 1, new Zone("Main", heatTarget: null, solarGainAtFullSun: 0), new FakeEconomySettings())
                { Supplier = supplier };

            Assert.That(supplier.TryBuyTrayStock(species, PropagationSource.Plug, 4), Is.EqualTo(StockPurchase.Locked));
            Assert.That(supplier.TryBuyMotherPlant(species), Is.EqualTo(StockPurchase.Locked));
            Assert.That(glasshouse.TryStartTray(new SlotCoord(0, 0), species, PropagationSource.Plug), Is.EqualTo(SlotActionResult.NotUnlocked));
            Assert.That(wallet.Money, Is.EqualTo(1_000_000), "Nothing is charged for locked stock.");

            Assert.That(glasshouse.TryStartTray(new SlotCoord(0, 0), species, PropagationSource.Seed), Is.EqualTo(SlotActionResult.TrayStarted));
        }

        [Test]
        public void Glasshouse_ReportsEachStageATrayReaches_IncludingPottingOn()
        {
            var species = SeedSpecies();
            var glasshouse = new Glasshouse(3, 1, new Zone("Main", heatTarget: null, solarGainAtFullSun: 0), new FakeEconomySettings());
            var reached = new System.Collections.Generic.List<GrowthStage>();
            glasshouse.TrayStageReached += tray => reached.Add(tray.Stage);
            glasshouse.TryPlaceFreeTray(new SlotCoord(0, 0), species, PropagationSource.Cutting, 6);

            // 10 rooting days, then 20 as young plants before it's ready for potting.
            for (var i = 0; i < 4 * 31; i++)
                glasshouse.Grow(0.25, 20, 1, 0);
            Assert.That(glasshouse.TryPotOn(new SlotCoord(0, 0)), Is.EqualTo(SlotActionResult.PottedOn));

            Assert.That(reached, Is.EqualTo(new[] { GrowthStage.Liner, GrowthStage.Finished }));
        }
    }
}
