using Plantita.Sim.Plants;

namespace Plantita.Sim.Greenhouse
{
    /// <summary>One bed in the greenhouse: a fixed light level and room for one plant.</summary>
    public sealed class Plot
    {
        private double lightLevel;

        internal Plot(PlotCoord coord, double lightLevel)
        {
            Coord = coord;
            LightLevel = lightLevel;
        }

        public PlotCoord Coord { get; }
        public Plant Plant { get; internal set; }
        public bool IsEmpty => Plant == null;

        /// <summary>0 (dark) to 1 (full sun). Pushed to the plant growing here, so shading a plot affects it immediately.</summary>
        public double LightLevel
        {
            get => lightLevel;
            set
            {
                lightLevel = value < 0 ? 0 : value > 1 ? 1 : value;
                if (Plant != null)
                    Plant.LightLevel = lightLevel;
            }
        }
    }
}
