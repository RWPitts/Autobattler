using System;

namespace Autobattler.Run
{
    /// <summary>Where a stop is on the map: its floor (1 to 13, then 14 for the boss) and its position on the floor (0 to 3, left to right).</summary>
    public readonly struct StopId : IEquatable<StopId>
    {
        public StopId(int floor, int index)
        {
            Floor = floor;
            Index = index;
        }

        public int Floor { get; }
        public int Index { get; }

        public bool Equals(StopId other)
        {
            return Floor == other.Floor && Index == other.Index;
        }

        public override bool Equals(object obj)
        {
            return obj is StopId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Floor * RunRules.MAX_STOPS_PER_FLOOR + Index;
        }

        public static bool operator ==(StopId a, StopId b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(StopId a, StopId b)
        {
            return !a.Equals(b);
        }

        public override string ToString()
        {
            return "floor " + Floor + " stop " + Index;
        }
    }
}
