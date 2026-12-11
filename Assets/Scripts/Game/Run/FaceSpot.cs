using System;

namespace Autobattler
{
    /// <summary>Where a face sits on the Dice tab: a tray face (0 to 17) or a spare face (its index among the spares).</summary>
    public readonly struct FaceSpot : IEquatable<FaceSpot>
    {
        private FaceSpot(bool isSpare, int index)
        {
            IsSpare = isSpare;
            Index = index;
        }

        public bool IsSpare { get; }

        public int Index { get; }

        public static FaceSpot DieFace(int face)
        {
            return new FaceSpot(false, face);
        }

        public static FaceSpot Spare(int spare)
        {
            return new FaceSpot(true, spare);
        }

        public bool Equals(FaceSpot other)
        {
            return IsSpare == other.IsSpare && Index == other.Index;
        }

        public override bool Equals(object obj)
        {
            return obj is FaceSpot other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (Index * 2) + (IsSpare ? 1 : 0);
        }
    }
}
