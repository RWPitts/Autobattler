using System;

namespace Autobattler.Run
{
    /// <summary>Which version of its move a unit fights with: its base move, a promotion branch's move, or that branch's mastered move.</summary>
    public readonly struct MoveForm : IEquatable<MoveForm>
    {
        /// <summary>The unit's own move, with no promotion.</summary>
        public static readonly MoveForm Base = new MoveForm(PromotionBranch.None, false);

        /// <param name="isMastered">Only counts with a branch: a unit with no branch always fights with its base move.</param>
        public MoveForm(PromotionBranch branch, bool isMastered)
        {
            Branch = branch;
            IsMastered = branch != PromotionBranch.None && isMastered;
        }

        public PromotionBranch Branch { get; }
        public bool IsMastered { get; }

        public bool Equals(MoveForm other) => Branch == other.Branch && IsMastered == other.IsMastered;
        public override bool Equals(object obj) => obj is MoveForm other && Equals(other);
        public override int GetHashCode() => ((int)Branch * 2) + (IsMastered ? 1 : 0);
        public static bool operator ==(MoveForm left, MoveForm right) => left.Equals(right);
        public static bool operator !=(MoveForm left, MoveForm right) => !left.Equals(right);
        public override string ToString() => IsMastered ? Branch + " (mastered)" : Branch.ToString();
    }
}
