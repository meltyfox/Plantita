using System;

namespace Plantita.Sim.Greenhouse
{
    /// <summary>A plot's position in the greenhouse grid. X runs across, Z runs from front (0) to back.</summary>
    public readonly struct PlotCoord : IEquatable<PlotCoord>
    {
        public PlotCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public int X { get; }
        public int Z { get; }

        public bool Equals(PlotCoord other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is PlotCoord other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Z;
        public override string ToString() => $"({X}, {Z})";

        public static bool operator ==(PlotCoord a, PlotCoord b) => a.Equals(b);
        public static bool operator !=(PlotCoord a, PlotCoord b) => !a.Equals(b);
    }
}
