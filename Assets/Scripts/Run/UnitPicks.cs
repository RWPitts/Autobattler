using System;

namespace Autobattler.Run
{
    /// <summary>
    /// The 3 promotion picks a unit has made: its branch, that branch's upgrade and its capstone, each None until made.
    /// Picks go in order (<see cref="NextPick"/>); Retrain may clear the upgrade of a unit that keeps its capstone.
    /// </summary>
    public readonly struct UnitPicks
    {
        /// <summary>The picks in the order a unit makes them.</summary>
        public static readonly PromotionPick[] ORDER = { PromotionPick.Branch, PromotionPick.Upgrade, PromotionPick.Capstone };

        public UnitPicks(PickOption branch, PickOption upgrade = PickOption.None, PickOption capstone = PickOption.None)
        {
            Branch = branch;
            Upgrade = upgrade;
            Capstone = capstone;
        }

        public PickOption Branch { get; }
        public PickOption Upgrade { get; }
        public PickOption Capstone { get; }

        /// <summary>The option taken at one pick, or None.</summary>
        public PickOption Of(PromotionPick pick)
        {
            switch (pick)
            {
                case PromotionPick.Branch: return Branch;
                case PromotionPick.Upgrade: return Upgrade;
                case PromotionPick.Capstone: return Capstone;
                default: return PickOption.None;
            }
        }

        /// <summary>These picks with one of them set to <paramref name="option"/>.</summary>
        public UnitPicks With(PromotionPick pick, PickOption option)
        {
            return new UnitPicks(
                pick == PromotionPick.Branch ? option : Branch,
                pick == PromotionPick.Upgrade ? option : Upgrade,
                pick == PromotionPick.Capstone ? option : Capstone);
        }

        /// <summary>The picks a unit at <paramref name="rank"/> can hold: each one whose level it has reached, nothing past the first it hasn't.</summary>
        public UnitPicks UpTo(int rank, Func<PromotionPick, int> levelOf)
        {
            UnitPicks kept = default;
            foreach (PromotionPick pick in ORDER)
            {
                if (rank < levelOf(pick))
                {
                    break;
                }

                kept = kept.With(pick, Of(pick));
            }

            return kept;
        }

        /// <summary>
        /// The pick a unit at <paramref name="rank"/> may make now: the first one in order it has not made, when it has
        /// reached that pick's level and the pick has at least one option with data; None otherwise.
        /// </summary>
        public PromotionPick NextPick(PromotionOptions options, int rank, Func<PromotionPick, int> levelOf)
        {
            foreach (PromotionPick pick in ORDER)
            {
                if (Of(pick) != PickOption.None)
                {
                    continue;
                }

                bool isOpen = rank >= levelOf(pick) && options.HasAny(pick, Branch);
                return isOpen ? pick : PromotionPick.None;
            }

            return PromotionPick.None;
        }

        public override string ToString() => Branch + "/" + Upgrade + "/" + Capstone;
    }
}
