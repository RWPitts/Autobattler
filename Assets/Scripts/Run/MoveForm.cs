using System;

namespace Autobattler.Run
{
    /// <summary>Which version of its move a unit fights with: its base move, a promotion branch's move, or that branch's upgraded move.</summary>
    public readonly struct MoveForm : IEquatable<MoveForm>
    {
        /// <summary>The unit's own move, with no promotion.</summary>
        public static readonly MoveForm Base = new MoveForm(PickOption.None, PickOption.None);

        /// <param name="upgrade">The branch's upgrade (First: its mastery, Second: its second upgrade); it only counts with a branch.</param>
        public MoveForm(PickOption branch, PickOption upgrade = PickOption.None)
        {
            Branch = branch;
            Upgrade = branch != PickOption.None ? upgrade : PickOption.None;
        }

        public PickOption Branch { get; }
        public PickOption Upgrade { get; }

        public bool Equals(MoveForm other) => Branch == other.Branch && Upgrade == other.Upgrade;
        public override bool Equals(object obj) => obj is MoveForm other && Equals(other);
        public override int GetHashCode() => ((int)Branch * 3) + (int)Upgrade;
        public static bool operator ==(MoveForm left, MoveForm right) => left.Equals(right);
        public static bool operator !=(MoveForm left, MoveForm right) => !left.Equals(right);
        public override string ToString() => Upgrade == PickOption.None ? Branch.ToString() : Branch + " (upgrade " + Upgrade + ")";
    }
}
