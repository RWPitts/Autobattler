using System;

namespace Autobattler.Run
{
    /// <summary>
    /// A run-wide boon, picked 1 of 3 three times per run. Its numbers are in <see cref="RunRules"/> and
    /// <see cref="RunBonuses"/> answers what it changes.
    /// </summary>
    public enum BoonKind
    {
        /// <summary>Bench units gain <see cref="RunRules.RESERVES_DRILL_BENCH_XP"/> XP after each won fight.</summary>
        ReservesDrill,

        /// <summary>Training gives <see cref="RunRules.MENTOR_TRAIN_XP"/> XP plus the copy's XP.</summary>
        Mentor,

        /// <summary>The first unit to fall in each fight costs no hearts.</summary>
        FieldMedic,

        /// <summary>Elite wins pay <see cref="RunRules.BOUNTY_HUNTER_GOLD"/> more gold, and their pick shows <see cref="RunRules.BOUNTY_HUNTER_OFFERS"/> cards.</summary>
        BountyHunter,

        /// <summary>Each camp gives <see cref="RunRules.LONG_REST_CAMP_CHOICES"/> of its choices.</summary>
        LongRest,

        /// <summary>Two normal pieces can be combined during any prep, at the usual price.</summary>
        FieldForge,

        /// <summary>During prep, a promoted unit may switch to its other branch, free, once per prep.</summary>
        Retrain,

        /// <summary>Party XP costs <see cref="RunRules.QUICK_STUDY_XP_COST"/> gold.</summary>
        QuickStudy,

        /// <summary>Picks 2 and 3 only: <see cref="RunRules.WIDER_RANKS_BOARD_BONUS"/> more unit on the board.</summary>
        WiderRanks,

        /// <summary>Picks 2 and 3 only: recruits join <see cref="RunRules.VETERAN_RECRUITS_RANK_BONUS"/> rank higher.</summary>
        VeteranRecruits,

        /// <summary>Picks 2 and 3 only: units of rank <see cref="RunRules.OLD_GUARD_FIRST_RANK"/> and up cost 1 heart less when they fall.</summary>
        OldGuard,

        /// <summary>Picks 2 and 3 only: each gear shop piece has a <see cref="RunRules.MASTERWORK_STOCK_PERCENT"/>% chance to be Masterwork, at the normal price.</summary>
        MasterworkStock,

        /// <summary>The first Rethrow of each prep costs no gold.</summary>
        LoadedDice,

        /// <summary>Claiming a die of a pair (not a triple) pays <see cref="RunRules.LUCKY_PAIRS_GOLD"/> gold more, whatever its face.</summary>
        LuckyPairs,

        /// <summary>At each Rethrow, every held die showing a unit from a Class, Gilded or Wild face rises <see cref="RunRules.STEADY_HAND_TIER_STEP"/> tier, up to <see cref="RunRules.TIERS"/>.</summary>
        SteadyHand,

        /// <summary>Every prep after the first has <see cref="RunRules.EXTRA_ROLL_ROLLS_PER_PREP"/> rolls.</summary>
        ExtraRoll,

        /// <summary>On taking it, <see cref="RunRules.GILDED_PATH_FACES"/> Class faces of the player's choice become Gilded faces.</summary>
        GildedPath,

        /// <summary>Gold faces pay <see cref="RunRules.FORTUNE_GOLD_FACE_GOLD"/> gold; offered only while a die holds a Gold face.</summary>
        Fortune,
    }

    /// <summary>What a boon knows about itself beyond its effect.</summary>
    public static class BoonKinds
    {
        /// <summary>Every boon, in enum order.</summary>
        public static readonly BoonKind[] ALL = (BoonKind[])Enum.GetValues(typeof(BoonKind));

        /// <summary>Whether the boon may appear in the first pick: the raw-power boons wait for picks 2 and 3, so an early pick can't snowball a strong start.</summary>
        public static bool FitsFirstPick(this BoonKind boon)
        {
            switch (boon)
            {
                case BoonKind.WiderRanks:
                case BoonKind.VeteranRecruits:
                case BoonKind.OldGuard:
                case BoonKind.MasterworkStock:
                    return false;
                default:
                    return true;
            }
        }
    }
}
