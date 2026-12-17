using System;

namespace Plantita.Sim.Greenhouse
{
    /// <summary>A bench slot's position in the glasshouse. X runs across, Z runs from front (0) to back.</summary>
    public readonly struct SlotCoord : IEquatable<SlotCoord>
    {
        public SlotCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public int X { get; }
        public int Z { get; }

        public bool Equals(SlotCoord other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is SlotCoord other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Z;
        public override string ToString() => $"({X}, {Z})";

        public static bool operator ==(SlotCoord a, SlotCoord b) => a.Equals(b);
        public static bool operator !=(SlotCoord a, SlotCoord b) => !a.Equals(b);

        /// <summary>Steps between two slots along the bench rows, for finding the nearest free slot.</summary>
        public int DistanceTo(SlotCoord other) => Math.Abs(X - other.X) + Math.Abs(Z - other.Z);
    }
}
