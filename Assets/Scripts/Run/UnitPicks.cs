using System;

namespace Autobattler.Run
{
    /// <summary>
    /// The 4 promotion picks a unit has made: its branch, that branch's upgrade, its capstone (each None until made) and the
    /// class it ascended into (null until then). Picks go in order (<see cref="NextPick"/>); Retrain may clear the upgrade
    /// of a unit that keeps its later picks.
    /// </summary>
    public readonly struct UnitPicks
    {
        /// <summary>The picks in the order a unit makes them.</summary>
        public static readonly PromotionPick[] ORDER = { PromotionPick.Branch, PromotionPick.Upgrade, PromotionPick.Capstone, PromotionPick.Ascension };

        public UnitPicks(PickOption branch, PickOption upgrade = PickOption.None, PickOption capstone = PickOption.None, UnitClass? ascended = null)
        {
            Branch = branch;
            Upgrade = upgrade;
            Capstone = capstone;
            Ascended = ascended;
        }

        public PickOption Branch { get; }
        public PickOption Upgrade { get; }
        public PickOption Capstone { get; }

        /// <summary>The other class whose rule it took at Ascension, or null.</summary>
        public UnitClass? Ascended { get; }

        /// <summary>Whether the pick has been made.</summary>
        public bool IsMade(PromotionPick pick)
        {
            return pick == PromotionPick.Ascension ? Ascended.HasValue : Of(pick) != PickOption.None;
        }

        /// <summary>The option taken at one of the first 3 picks, or None; Ascension takes a class (<see cref="Ascended"/>), not an option.</summary>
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

        /// <summary>These picks with one of the first 3 set to <paramref name="option"/>.</summary>
        public UnitPicks With(PromotionPick pick, PickOption option)
        {
            return new UnitPicks(
                pick == PromotionPick.Branch ? option : Branch,
                pick == PromotionPick.Upgrade ? option : Upgrade,
                pick == PromotionPick.Capstone ? option : Capstone,
                Ascended);
        }

        /// <summary>These picks with the Ascension set to <paramref name="ascended"/>.</summary>
        public UnitPicks WithAscension(UnitClass? ascended)
        {
            return new UnitPicks(Branch, Upgrade, Capstone, ascended);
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

                kept = pick == PromotionPick.Ascension ? kept.WithAscension(Ascended) : kept.With(pick, Of(pick));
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
                if (IsMade(pick))
                {
                    continue;
                }

                bool isOpen = rank >= levelOf(pick) && options.HasAny(pick, Branch);
                return isOpen ? pick : PromotionPick.None;
            }

            return PromotionPick.None;
        }

        public override string ToString() => Branch + "/" + Upgrade + "/" + Capstone + "/" + (Ascended?.ToString() ?? "None");
    }
}
