using System;

namespace Autobattler.Run
{
    /// <summary>Where a piece of gear the player owns is: in the Armory at an index, or worn by the unit in a slot at an index of its gear.</summary>
    public readonly struct GearLocation : IEquatable<GearLocation>
    {
        private GearLocation(bool isWorn, Slot unit, int index)
        {
            IsWorn = isWorn;
            Unit = unit;
            Index = index;
        }

        /// <summary>Whether a unit wears the piece (else it is in the Armory).</summary>
        public bool IsWorn { get; }

        /// <summary>The slot of the unit wearing the piece; meaningless for an Armory piece.</summary>
        public Slot Unit { get; }

        /// <summary>The piece's index in the Armory, or in the wearing unit's gear.</summary>
        public int Index { get; }

        public static GearLocation InArmory(int armoryIndex)
        {
            return new GearLocation(false, default, armoryIndex);
        }

        public static GearLocation Worn(Slot unit, int gearIndex)
        {
            return new GearLocation(true, unit, gearIndex);
        }

        /// <summary>
        /// Where the piece here is once the piece at <paramref name="removed"/> is taken away: one place earlier when
        /// that piece sat before it in the same list (the Armory, or the same unit's gear), else unchanged. The
        /// blacksmith's new piece is at <c>first.AfterRemoving(second)</c>.
        /// </summary>
        public GearLocation AfterRemoving(GearLocation removed)
        {
            bool isSameList = IsWorn == removed.IsWorn && (!IsWorn || Unit.Equals(removed.Unit));
            return isSameList && removed.Index < Index ? new GearLocation(IsWorn, Unit, Index - 1) : this;
        }

        public bool Equals(GearLocation other)
        {
            return IsWorn == other.IsWorn && Index == other.Index && (!IsWorn || Unit.Equals(other.Unit));
        }

        public override bool Equals(object obj)
        {
            return obj is GearLocation other && Equals(other);
        }

        public override int GetHashCode()
        {
            return IsWorn ? (Unit.GetHashCode() * 31 + Index) * 2 + 1 : Index * 2;
        }

        public override string ToString()
        {
            return IsWorn ? Unit + " gear " + Index : "Armory " + Index;
        }
    }
}
