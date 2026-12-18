using Plantita.Sim.Plants;

namespace Plantita.Sim.Greenhouse
{
    /// <summary>One place on a bench: holds a single tray or a single mother plant, or nothing.</summary>
    public sealed class BenchSlot
    {
        private double lightFactor;

        internal BenchSlot(SlotCoord coord, Zone zone, double lightFactor)
        {
            Coord = coord;
            Zone = zone;
            LightFactor = lightFactor;
        }

        public SlotCoord Coord { get; }
        public Zone Zone { get; }

        /// <summary>0 to 1: the share of daylight that reaches this slot. Below 1 under shading.</summary>
        public double LightFactor
        {
            get => lightFactor;
            set => lightFactor = value < 0 ? 0 : value > 1 ? 1 : value;
        }

        public Tray Tray { get; internal set; }
        public MotherPlant Mother { get; internal set; }

        public bool IsEmpty => Tray == null && Mother == null;

        /// <summary>Whether the nursery has bought this slot. Only owned slots take plants.</summary>
        public bool IsOwned { get; internal set; } = true;

        /// <summary>Owned and empty: somewhere a new tray or plant can go.</summary>
        public bool IsFree => IsOwned && IsEmpty;

        /// <summary>The needs of whatever is here, or null when empty.</summary>
        public PlantNeeds Needs => Tray?.Needs ?? Mother?.Needs;
    }
}
