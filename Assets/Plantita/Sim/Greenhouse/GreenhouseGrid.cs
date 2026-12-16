using System;
using System.Collections.Generic;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Greenhouse
{
    /// <summary>
    /// The beds the player plants into. Owns which plant is where; the Simulation still owns ticking them,
    /// so plants outside a grid (the M1 sandbox) keep working.
    /// </summary>
    public sealed class GreenhouseGrid
    {
        private readonly Simulation simulation;
        private readonly Plot[] plots;

        public GreenhouseGrid(Simulation simulation, int width, int depth, double defaultLightLevel = 1)
        {
            this.simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
            if (width < 1)
                throw new ArgumentOutOfRangeException(nameof(width));
            if (depth < 1)
                throw new ArgumentOutOfRangeException(nameof(depth));

            Width = width;
            Depth = depth;
            plots = new Plot[width * depth];
            for (var z = 0; z < depth; z++)
            for (var x = 0; x < width; x++)
                plots[z * width + x] = new Plot(new PlotCoord(x, z), defaultLightLevel);
        }

        public int Width { get; }
        public int Depth { get; }
        public IReadOnlyList<Plot> Plots => plots;

        /// <summary>Pays for seeds when planting. Null plants for free.</summary>
        public ISeedSupplier SeedSupplier { get; set; }

        /// <summary>Raised after a plot gains or loses its plant.</summary>
        public event Action<Plot> PlotContentsChanged;

        /// <summary>Raised after a plant is watered, so views can show it at once rather than on the next tick.</summary>
        public event Action<Plot> Watered;

        /// <summary>Raised after a harvest, with the plot it came from.</summary>
        public event Action<Plot, Harvest> Harvested;

        public bool Contains(PlotCoord coord) => coord.X >= 0 && coord.X < Width && coord.Z >= 0 && coord.Z < Depth;

        public Plot GetPlot(PlotCoord coord) => Contains(coord) ? plots[coord.Z * Width + coord.X] : null;

        public PlotActionResult TryPlant(PlotCoord coord, ISpeciesDefinition species)
        {
            var plot = GetPlot(coord);
            if (plot == null)
                return PlotActionResult.OutOfBounds;
            if (species == null)
                return PlotActionResult.NoSeedSelected;
            if (!plot.IsEmpty)
                return PlotActionResult.PlotOccupied;

            // Paid only once the plot is known to be free, so a tap on an occupied bed never costs money.
            var purchase = SeedSupplier?.TryBuySeed(species) ?? SeedPurchase.Bought;
            if (purchase == SeedPurchase.NotEnoughMoney)
                return PlotActionResult.NotEnoughMoney;
            if (purchase == SeedPurchase.SpeciesLocked)
                return PlotActionResult.SpeciesLocked;

            var plant = simulation.SpawnPlant(species);
            plant.LightLevel = plot.LightLevel;
            plot.Plant = plant;
            PlotContentsChanged?.Invoke(plot);
            return PlotActionResult.Planted;
        }

        public PlotActionResult TryWater(PlotCoord coord)
        {
            var plot = GetPlot(coord);
            if (plot == null)
                return PlotActionResult.OutOfBounds;
            if (plot.IsEmpty)
                return PlotActionResult.PlotEmpty;

            plot.Plant.Water();
            Watered?.Invoke(plot);
            return PlotActionResult.Watered;
        }

        public PlotActionResult TryHarvest(PlotCoord coord, out Harvest harvest)
        {
            harvest = default;
            var plot = GetPlot(coord);
            if (plot == null)
                return PlotActionResult.OutOfBounds;
            if (plot.IsEmpty)
                return PlotActionResult.PlotEmpty;
            if (!plot.Plant.IsFullyGrown)
                return PlotActionResult.NotFullyGrown;

            var plant = plot.Plant;
            harvest = new Harvest(plant.Species, plant.QualityStars);
            simulation.RemovePlant(plant);
            plot.Plant = null;
            PlotContentsChanged?.Invoke(plot);
            Harvested?.Invoke(plot, harvest);
            return PlotActionResult.Harvested;
        }

        /// <summary>
        /// The single tap action: plant into an empty plot, water a growing plant, harvest a grown one.
        /// One gesture keeps touch play simple; it lives in the sim so the rule is unit tested, not buried in input code.
        /// </summary>
        public PlotActionResult Tend(PlotCoord coord, ISpeciesDefinition selectedSeed)
        {
            var plot = GetPlot(coord);
            if (plot == null)
                return PlotActionResult.OutOfBounds;
            if (plot.IsEmpty)
                return TryPlant(coord, selectedSeed);

            return plot.Plant.IsFullyGrown ? TryHarvest(coord, out _) : TryWater(coord);
        }
    }
}
