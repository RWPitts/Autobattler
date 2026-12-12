using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// Which options of its 4 promotion picks one kind of unit has. Both branches always exist, and so does the first upgrade
    /// (the branch's mastery). The second upgrade of each branch and the class's 2 capstones only count once their data
    /// exists, and Ascension offers only the classes whose rule works on the unit, so a pick with no option is never
    /// offered. It also holds what each capstone does in the fight.
    /// </summary>
    public sealed class PromotionOptions
    {
        /// <summary>Both branches, each with its mastery alone, and no capstone.</summary>
        public static readonly PromotionOptions Default = new PromotionOptions(false, false, false, false);

        private readonly bool firstBranchHasSecondUpgrade;
        private readonly bool secondBranchHasSecondUpgrade;
        private readonly bool hasFirstCapstone;
        private readonly bool hasSecondCapstone;
        private readonly CapstoneRule firstCapstone;
        private readonly CapstoneRule secondCapstone;
        private readonly UnitClass[] ascensions;

        /// <param name="firstCapstone">What the class's first capstone does in the fight; default for nothing.</param>
        /// <param name="secondCapstone">What the class's second capstone does in the fight; default for nothing.</param>
        /// <param name="ascensions">The other classes whose rule works on the unit, which Ascension offers; none when null.</param>
        public PromotionOptions(bool firstBranchHasSecondUpgrade, bool secondBranchHasSecondUpgrade, bool hasFirstCapstone, bool hasSecondCapstone,
            CapstoneRule firstCapstone = default, CapstoneRule secondCapstone = default, IReadOnlyList<UnitClass> ascensions = null)
        {
            this.firstBranchHasSecondUpgrade = firstBranchHasSecondUpgrade;
            this.secondBranchHasSecondUpgrade = secondBranchHasSecondUpgrade;
            this.hasFirstCapstone = hasFirstCapstone;
            this.hasSecondCapstone = hasSecondCapstone;
            this.firstCapstone = firstCapstone;
            this.secondCapstone = secondCapstone;
            this.ascensions = ascensions != null ? new List<UnitClass>(ascensions).ToArray() : Array.Empty<UnitClass>();
        }

        /// <summary>The classes Ascension may offer the unit, in class order; a run offers those of them in its rotation.</summary>
        public IReadOnlyList<UnitClass> Ascensions => ascensions;

        /// <summary>What the capstone taken at <paramref name="option"/> does in the fight; default (None) for no capstone.</summary>
        public CapstoneRule CapstoneOf(PickOption option)
        {
            return option == PickOption.First ? firstCapstone : option == PickOption.Second ? secondCapstone : default;
        }

        /// <summary>Whether an option of a pick has data; for the upgrade, the option of the given branch.</summary>
        public bool Has(PromotionPick pick, PickOption branch, PickOption option)
        {
            if (option != PickOption.First && option != PickOption.Second)
            {
                return false;
            }

            switch (pick)
            {
                case PromotionPick.Branch:
                    return true;
                case PromotionPick.Upgrade:
                    return HasUpgrade(branch, option);
                case PromotionPick.Capstone:
                    return option == PickOption.First ? hasFirstCapstone : hasSecondCapstone;
                default:
                    return false;
            }
        }

        /// <summary>Whether a pick has at least one option; for the upgrade, of the given branch.</summary>
        public bool HasAny(PromotionPick pick, PickOption branch)
        {
            if (pick == PromotionPick.Ascension)
            {
                return ascensions.Length > 0;
            }

            return Has(pick, branch, PickOption.First) || Has(pick, branch, PickOption.Second);
        }

        private bool HasUpgrade(PickOption branch, PickOption option)
        {
            if (branch == PickOption.None)
            {
                return false;
            }

            if (option == PickOption.First)
            {
                return true;
            }

            return branch == PickOption.First ? firstBranchHasSecondUpgrade : secondBranchHasSecondUpgrade;
        }
    }
}
