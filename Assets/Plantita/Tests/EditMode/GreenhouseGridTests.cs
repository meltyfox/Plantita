using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    public class GreenhouseGridTests
    {
        private Simulation sim;
        private GreenhouseGrid grid;
        private FakeSpecies species;

        [SetUp]
        public void CreateGrid()
        {
            sim = new Simulation();
            grid = new GreenhouseGrid(sim, width: 4, depth: 3);
            species = new FakeSpecies();
        }

        private void GrowEverythingToMature() => sim.Clock.RunTicks(10_000);

        [Test]
        public void NewGrid_HasOneEmptyPlotPerCell_WithMatchingCoords()
        {
            Assert.That(grid.Plots.Count, Is.EqualTo(12));
            Assert.That(grid.Plots, Has.All.Matches<Plot>(p => p.IsEmpty));
            Assert.That(grid.GetPlot(new PlotCoord(3, 2)).Coord, Is.EqualTo(new PlotCoord(3, 2)));
        }

        [TestCase(-1, 0)]
        [TestCase(4, 0)]
        [TestCase(0, 3)]
        public void ActionsOutsideTheGrid_ReturnOutOfBounds(int x, int z)
        {
            var coord = new PlotCoord(x, z);

            Assert.That(grid.GetPlot(coord), Is.Null);
            Assert.That(grid.TryPlant(coord, species), Is.EqualTo(PlotActionResult.OutOfBounds));
            Assert.That(grid.TryWater(coord), Is.EqualTo(PlotActionResult.OutOfBounds));
            Assert.That(grid.Tend(coord, species), Is.EqualTo(PlotActionResult.OutOfBounds));
        }

        [Test]
        public void Planting_PutsAPlantInThePlot_AndTheSimTicksIt()
        {
            var coord = new PlotCoord(1, 1);

            var result = grid.TryPlant(coord, species);

            Assert.That(result, Is.EqualTo(PlotActionResult.Planted));
            var plant = grid.GetPlot(coord).Plant;
            Assert.That(plant, Is.Not.Null);
            Assert.That(plant.Species, Is.SameAs(species));
            Assert.That(sim.Plants, Contains.Item(plant));
        }

        [Test]
        public void PlantingAnOccupiedPlot_IsRefused_AndKeepsTheOriginalPlant()
        {
            var coord = new PlotCoord(0, 0);
            grid.TryPlant(coord, species);
            var original = grid.GetPlot(coord).Plant;

            var result = grid.TryPlant(coord, new FakeSpecies());

            Assert.That(result, Is.EqualTo(PlotActionResult.PlotOccupied));
            Assert.That(grid.GetPlot(coord).Plant, Is.SameAs(original));
            Assert.That(sim.Plants, Has.Count.EqualTo(1));
        }

        [Test]
        public void PlantingWithNoSeed_IsRefused()
        {
            Assert.That(grid.TryPlant(new PlotCoord(0, 0), null), Is.EqualTo(PlotActionResult.NoSeedSelected));
            Assert.That(sim.Plants, Is.Empty);
        }

        [Test]
        public void Plant_TakesItsLightFromThePlot_IncludingLaterChanges()
        {
            var coord = new PlotCoord(2, 2);
            var plot = grid.GetPlot(coord);
            plot.LightLevel = 0.4;

            grid.TryPlant(coord, species);
            Assert.That(plot.Plant.LightLevel, Is.EqualTo(0.4));

            plot.LightLevel = 0.9;
            Assert.That(plot.Plant.LightLevel, Is.EqualTo(0.9));
        }

        [Test]
        public void WateringAnEmptyPlot_IsRefused()
        {
            Assert.That(grid.TryWater(new PlotCoord(0, 0)), Is.EqualTo(PlotActionResult.PlotEmpty));
        }

        [Test]
        public void HarvestingAGrowingPlant_IsRefused_AndLeavesItInPlace()
        {
            var coord = new PlotCoord(0, 0);
            grid.TryPlant(coord, species);

            var result = grid.TryHarvest(coord, out _);

            Assert.That(result, Is.EqualTo(PlotActionResult.NotFullyGrown));
            Assert.That(grid.GetPlot(coord).IsEmpty, Is.False);
        }

        [Test]
        public void HarvestingAGrownPlant_EmptiesThePlot_RemovesItFromTheSim_AndReportsQuality()
        {
            var coord = new PlotCoord(0, 0);
            grid.TryPlant(coord, species);
            GrowEverythingToMature();
            var plant = grid.GetPlot(coord).Plant;

            var result = grid.TryHarvest(coord, out var harvest);

            Assert.That(result, Is.EqualTo(PlotActionResult.Harvested));
            Assert.That(grid.GetPlot(coord).IsEmpty, Is.True);
            Assert.That(sim.Plants, Has.No.Member(plant));
            Assert.That(harvest.Species, Is.SameAs(species));
            Assert.That(harvest.QualityStars, Is.EqualTo(3));
        }

        [Test]
        public void Tend_PlantsWatersThenHarvests_DependingOnThePlot()
        {
            species.DrainPerSecond = 0.1;
            var coord = new PlotCoord(1, 0);

            Assert.That(grid.Tend(coord, species), Is.EqualTo(PlotActionResult.Planted));

            sim.Clock.RunTicks(4);
            Assert.That(grid.GetPlot(coord).Plant.WaterLevel, Is.LessThan(1));
            Assert.That(grid.Tend(coord, species), Is.EqualTo(PlotActionResult.Watered));
            Assert.That(grid.GetPlot(coord).Plant.WaterLevel, Is.EqualTo(1));

            GrowEverythingToMature();
            Assert.That(grid.Tend(coord, species), Is.EqualTo(PlotActionResult.Harvested));
            Assert.That(grid.GetPlot(coord).IsEmpty, Is.True);
        }

        [Test]
        public void Tend_OnAnEmptyPlotWithNoSeed_ReportsNoSeedSelected()
        {
            Assert.That(grid.Tend(new PlotCoord(0, 0), null), Is.EqualTo(PlotActionResult.NoSeedSelected));
        }

        [Test]
        public void Events_ReportContentsChangesAndHarvests()
        {
            var coord = new PlotCoord(0, 0);
            var changedPlots = new List<Plot>();
            var harvests = new List<Harvest>();
            var watered = new List<Plot>();
            grid.Watered += watered.Add;
            grid.PlotContentsChanged += changedPlots.Add;
            grid.Harvested += (_, harvest) => harvests.Add(harvest);

            grid.Tend(coord, species);
            grid.Tend(coord, species); // water: contents unchanged
            GrowEverythingToMature();
            grid.Tend(coord, species);

            Assert.That(changedPlots, Has.Count.EqualTo(2));
            Assert.That(changedPlots, Has.All.Matches<Plot>(p => p.Coord == coord));
            Assert.That(harvests, Has.Count.EqualTo(1));
            Assert.That(watered, Has.Count.EqualTo(1));
        }

        [Test]
        public void PlantsInDifferentPlots_GrowIndependently()
        {
            var sunny = new PlotCoord(0, 0);
            var shaded = new PlotCoord(1, 0);
            var lightSensitive = new FakeSpecies { AlwaysHappyWithLight = false };
            grid.GetPlot(shaded).LightLevel = 0.5;
            grid.TryPlant(sunny, lightSensitive);
            grid.TryPlant(shaded, lightSensitive);

            sim.Clock.RunTicks(40); // 10 s: exactly the Seed stage at full light.

            Assert.That(grid.GetPlot(sunny).Plant.Stage, Is.EqualTo(GrowthStage.Sprout));
            Assert.That(grid.GetPlot(shaded).Plant.Stage, Is.EqualTo(GrowthStage.Seed));
        }
    }
}
