using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    public class GlasshouseTests
    {
        private sealed class CountingSupplier : IStockSupplier
        {
            public StockPurchase Answer = StockPurchase.Bought;
            public readonly List<string> Calls = new List<string>();

            public StockPurchase TryBuyTrayStock(ISpeciesDefinition species, PropagationSource source, int count)
            {
                Calls.Add($"{source} x{count}");
                return Answer;
            }

            public StockPurchase TryBuyMotherPlant(ISpeciesDefinition species)
            {
                Calls.Add("mother");
                return Answer;
            }

            public StockPurchase TryPayForPottingOn(ISpeciesDefinition species, int count)
            {
                Calls.Add($"pot on x{count}");
                return Answer;
            }
        }

        private FakeSpecies species;
        private FakeEconomySettings settings;
        private Zone zone;
        private Glasshouse glasshouse;
        private CountingSupplier supplier;

        private static readonly SlotCoord Origin = new SlotCoord(0, 0);

        [SetUp]
        public void CreateGlasshouse()
        {
            species = new FakeSpecies();
            settings = new FakeEconomySettings();
            zone = new Zone("Main", heatTarget: null, solarGainAtFullSun: 0);
            supplier = new CountingSupplier();
            glasshouse = new Glasshouse(3, 2, zone, settings) { Supplier = supplier };
        }

        private void GrowDays(double days)
        {
            for (var i = 0; i < days * 4; i++)
                glasshouse.Grow(0.25, outsideTemperature: 20, daylight: 1, dryingRate: 0);
        }

        private Tray ReadyLinerTray(SlotCoord coord, int count)
        {
            Assert.That(glasshouse.TryPlaceFreeTray(coord, species, PropagationSource.Plug, count), Is.True);
            GrowDays(species.DaysPerStage[1]);
            Assert.That(glasshouse.GetSlot(coord).Tray.IsReadyToPotOn, Is.True);
            return glasshouse.GetSlot(coord).Tray;
        }

        [Test]
        public void NewGlasshouse_HasEmptySlotsInOneZone()
        {
            Assert.That(glasshouse.Slots.Count, Is.EqualTo(6));
            Assert.That(glasshouse.Slots, Has.All.Matches<BenchSlot>(s => s.IsEmpty && s.Zone == zone));
            Assert.That(glasshouse.GetSlot(new SlotCoord(3, 0)), Is.Null);
        }

        [TestCase(PropagationSource.Plug, 12, "Plug x12")]
        [TestCase(PropagationSource.Seed, 24, "Seed x24")]
        public void StartingATray_FillsTheSlotWithTheSpeciesCountForItsStage(PropagationSource source, int count, string paid)
        {
            Assert.That(glasshouse.TryStartTray(Origin, species, source), Is.EqualTo(SlotActionResult.TrayStarted));

            Assert.That(glasshouse.GetSlot(Origin).Tray.Count, Is.EqualTo(count));
            Assert.That(supplier.Calls, Is.EqualTo(new[] { paid }));
        }

        [Test]
        public void StartingATray_InAnOccupiedSlot_FailsWithoutPaying()
        {
            glasshouse.TryStartTray(Origin, species, PropagationSource.Plug);
            supplier.Calls.Clear();

            Assert.That(glasshouse.TryStartTray(Origin, species, PropagationSource.Plug), Is.EqualTo(SlotActionResult.SlotOccupied));
            Assert.That(supplier.Calls, Is.Empty);
        }

        [Test]
        public void StartingATray_FromASourceTheSpeciesDoesntAllow_IsNotAvailable()
        {
            species.Sources.Remove(PropagationSource.Seed);

            Assert.That(glasshouse.TryStartTray(Origin, species, PropagationSource.Seed), Is.EqualTo(SlotActionResult.NotAvailable));
            Assert.That(glasshouse.TryStartTray(Origin, species, PropagationSource.Cutting), Is.EqualTo(SlotActionResult.NotAvailable),
                "Cuttings come from a mother plant, never from the supplier.");
            Assert.That(glasshouse.GetSlot(Origin).IsEmpty, Is.True);
        }

        [Test]
        public void StartingATray_WithoutEnoughMoney_LeavesTheSlotEmpty()
        {
            supplier.Answer = StockPurchase.NotEnoughMoney;

            Assert.That(glasshouse.TryStartTray(Origin, species, PropagationSource.Plug), Is.EqualTo(SlotActionResult.NotEnoughMoney));
            Assert.That(glasshouse.GetSlot(Origin).IsEmpty, Is.True);
        }

        [Test]
        public void SeedTrays_LoseBetweenNoneAndTheWorstGerminationRate()
        {
            species.MinGermination = 0.5;
            var big = new Glasshouse(10, 10, zone, settings, germinationSeed: 3);
            foreach (var slot in big.Slots)
                big.TryStartTray(slot.Coord, species, PropagationSource.Seed);

            for (var i = 0; i < 4 * 16; i++)
                big.Grow(0.25, 20, 1, 0);

            var counts = new List<int>();
            foreach (var slot in big.Slots)
                counts.Add(slot.Tray.Count);
            Assert.That(counts, Has.All.InRange(12, 24));
            Assert.That(counts, Is.Not.All.EqualTo(counts[0]));
        }

        [Test]
        public void Grow_GivesEachSlotTheZoneTemperature_AndItsShareOfDaylight()
        {
            zone.HeatTarget = 18;
            zone.SolarGainAtFullSun = 10;
            glasshouse.TryPlaceFreeTray(Origin, species, PropagationSource.Cutting, 10);
            glasshouse.GetSlot(Origin).LightFactor = 0.5;

            glasshouse.Grow(0.25, outsideTemperature: 2, daylight: 0.6, dryingRate: 1.5);

            var conditions = glasshouse.GetSlot(Origin).Tray.Needs.Conditions;
            Assert.That(conditions.Light, Is.EqualTo(0.3).Within(1e-9));
            Assert.That(conditions.Temperature, Is.EqualTo(18), "2 °C outside + 6 °C of sun is under the heat target.");
            Assert.That(conditions.DryingRate, Is.EqualTo(1.5));
        }

        [TestCase(null, 30, 0.5, 35)]
        [TestCase(18.0, 30, 0.5, 35)]
        [TestCase(18.0, 5, 0, 18)]
        [TestCase(null, 5, 0, 5)]
        public void ZoneTemperature_IsOutsidePlusSun_HeldAtOrAboveTheHeatTarget(double? heatTarget, double outside, double daylight, double expected)
        {
            var heated = new Zone("Test", heatTarget, solarGainAtFullSun: 10);

            Assert.That(heated.GetTemperature(outside, daylight), Is.EqualTo(expected).Within(1e-9));
        }

        [Test]
        public void TakingCuttings_FillsAnEmptySlot_UpToAPropagationTray()
        {
            species.CuttingsPerSet = 30;
            glasshouse.TryPlaceFreeMotherPlant(Origin, species);
            GrowDays(species.CuttingDays);
            var target = new SlotCoord(2, 1);

            Assert.That(glasshouse.TryTakeCuttings(Origin, target), Is.EqualTo(SlotActionResult.CuttingsTaken));

            var tray = glasshouse.GetSlot(target).Tray;
            Assert.That(tray.Count, Is.EqualTo(24));
            Assert.That(tray.Source, Is.EqualTo(PropagationSource.Cutting));
            Assert.That(glasshouse.GetSlot(Origin).Mother.CuttingsReady, Is.EqualTo(6));
            Assert.That(supplier.Calls, Is.Empty, "Cuttings are free.");
        }

        [Test]
        public void TakingCuttings_BeforeTheyreReady_Fails()
        {
            glasshouse.TryPlaceFreeMotherPlant(Origin, species);

            Assert.That(glasshouse.TryTakeCuttings(Origin, new SlotCoord(1, 0)), Is.EqualTo(SlotActionResult.NoCuttingsReady));
        }

        [Test]
        public void PottingOn_MovesALinerTrayToFinished_AndPaysPerPlant()
        {
            ReadyLinerTray(Origin, 6);
            supplier.Calls.Clear();

            Assert.That(glasshouse.TryPotOn(Origin), Is.EqualTo(SlotActionResult.PottedOn));

            var tray = glasshouse.GetSlot(Origin).Tray;
            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Finished));
            Assert.That(tray.Count, Is.EqualTo(6));
            Assert.That(supplier.Calls, Is.EqualTo(new[] { "pot on x6" }));
        }

        [Test]
        public void PottingOn_MovesPlantsThatNoLongerFit_ToTheNearestEmptySlots()
        {
            ReadyLinerTray(new SlotCoord(1, 0), 12);

            Assert.That(glasshouse.TryPotOn(new SlotCoord(1, 0)), Is.EqualTo(SlotActionResult.PottedOn));

            var original = glasshouse.GetSlot(new SlotCoord(1, 0)).Tray;
            var overflow = glasshouse.GetSlot(Origin).Tray;
            Assert.That(original.Count, Is.EqualTo(6));
            Assert.That(overflow.Count, Is.EqualTo(6));
            Assert.That(overflow.Stage, Is.EqualTo(GrowthStage.Finished));
            Assert.That(overflow.AverageSatisfaction, Is.EqualTo(original.AverageSatisfaction));
        }

        [Test]
        public void PottingOn_WithNoRoomForTheOverflow_DoesNothingAndCostsNothing()
        {
            ReadyLinerTray(Origin, 12);
            foreach (var slot in glasshouse.Slots)
                if (slot.IsEmpty)
                    glasshouse.TryPlaceFreeTray(slot.Coord, species, PropagationSource.Cutting, 1);
            supplier.Calls.Clear();

            Assert.That(glasshouse.TryPotOn(Origin), Is.EqualTo(SlotActionResult.NoFreeSlot));
            Assert.That(glasshouse.GetSlot(Origin).Tray.Stage, Is.EqualTo(GrowthStage.Liner));
            Assert.That(supplier.Calls, Is.Empty);
        }

        [Test]
        public void PottingOn_BeforeTheLinersAreGrown_IsNotReady()
        {
            glasshouse.TryPlaceFreeTray(Origin, species, PropagationSource.Plug, 6);

            Assert.That(glasshouse.TryPotOn(Origin), Is.EqualTo(SlotActionResult.NotReady));
        }

        [Test]
        public void Tend_StartsTheChosenStock_OnAnEmptySlot()
        {
            Assert.That(glasshouse.Tend(Origin, new StockChoice(species, StockKind.Plug)), Is.EqualTo(SlotActionResult.TrayStarted));
            Assert.That(glasshouse.Tend(new SlotCoord(1, 0), new StockChoice(species, StockKind.MotherPlant)),
                Is.EqualTo(SlotActionResult.MotherPlaced));
            Assert.That(glasshouse.Tend(new SlotCoord(2, 0), StockChoice.None), Is.EqualTo(SlotActionResult.NothingSelected));
        }

        [Test]
        public void Tend_WithCuttingsChosen_TakesThemFromAMotherOfThatSpecies()
        {
            glasshouse.TryPlaceFreeMotherPlant(Origin, species);
            var target = new SlotCoord(2, 1);
            Assert.That(glasshouse.Tend(target, new StockChoice(species, StockKind.Cutting)), Is.EqualTo(SlotActionResult.NoCuttingsReady));

            GrowDays(species.CuttingDays);

            Assert.That(glasshouse.Tend(target, new StockChoice(species, StockKind.Cutting)), Is.EqualTo(SlotActionResult.CuttingsTaken));
            Assert.That(glasshouse.GetSlot(target).Tray, Is.Not.Null);
        }

        [Test]
        public void Tend_OnAMotherWithCuttingsReady_PutsThemInTheNearestFreeSlot()
        {
            glasshouse.TryPlaceFreeMotherPlant(Origin, species);
            GrowDays(species.CuttingDays);

            Assert.That(glasshouse.Tend(Origin, StockChoice.None), Is.EqualTo(SlotActionResult.CuttingsTaken));
            Assert.That(glasshouse.GetSlot(new SlotCoord(1, 0)).Tray.Count, Is.EqualTo(24));
        }

        [Test]
        public void Tend_PotsOnAReadyLinerTray_AndWatersAnythingElse()
        {
            ReadyLinerTray(Origin, 6);
            glasshouse.TryPlaceFreeTray(new SlotCoord(1, 0), species, PropagationSource.Cutting, 6);

            Assert.That(glasshouse.Tend(Origin, StockChoice.None), Is.EqualTo(SlotActionResult.PottedOn));
            Assert.That(glasshouse.Tend(new SlotCoord(1, 0), StockChoice.None), Is.EqualTo(SlotActionResult.Watered));
        }

        [Test]
        public void SlotContentsChanged_FiresForPlacementAndCountChanges()
        {
            var changed = new List<SlotCoord>();
            glasshouse.SlotContentsChanged += slot => changed.Add(slot.Coord);

            ReadyLinerTray(new SlotCoord(1, 0), 12);
            glasshouse.TryPotOn(new SlotCoord(1, 0));

            Assert.That(changed, Does.Contain(new SlotCoord(1, 0)));
            Assert.That(changed, Does.Contain(Origin));
        }

        [Test]
        public void FindNearestEmptySlots_OrdersByDistance_ThenFrontToBackLeftToRight()
        {
            var found = glasshouse.FindNearestEmptySlots(new SlotCoord(1, 0), 3);

            Assert.That(found.ConvertAll(s => s.Coord),
                Is.EqualTo(new[] { new SlotCoord(1, 0), new SlotCoord(0, 0), new SlotCoord(2, 0) }));
        }
    }
}
