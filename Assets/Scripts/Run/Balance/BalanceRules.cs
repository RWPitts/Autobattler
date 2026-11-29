namespace Autobattler.Run
{
    /// <summary>
    /// The assumptions of the balance report, in one place. The report measures fights with the simulation, which has
    /// no random rule yet, so a "trial" is a different formation of the same units, not a different seed.
    /// </summary>
    public static class BalanceRules
    {
        /// <summary>How many formations of a team each matchup is fought with.</summary>
        public const int TRIALS = 5;

        /// <summary>A matchup is won when at least this many of its trials are won (a majority).</summary>
        public const int WIN_TRIALS = 3;

        /// <summary>The XP a unit that is fielded for a won fight earns: 2 for being on the board and 1 for the win.</summary>
        public const int WON_FIGHT_UNIT_XP = RunRules.FIGHT_UNIT_XP + RunRules.WIN_UNIT_XP;

        /// <summary>The fights of a typical Act 1 path: about half the 13 floors are fights.</summary>
        public const int TYPICAL_PATH_FIGHTS = 9;

        /// <summary>The ratio shown when no reference board beats a group.</summary>
        public const int NO_WINNING_BOARD_PERCENT = 999;

        /// <summary>How many random boards the imperfect board check fights every group with, on each measured floor.</summary>
        public const int RANDOM_BOARDS = 16;

        /// <summary>The seed the random boards are derived from: the same boards on every report, the same for every group on a floor.</summary>
        public const int RANDOM_BOARD_SEED = 4004;

        /// <summary>
        /// Placeholder share of the income a typical player spends on recruiting (XP and rethrows); the rest stands for
        /// gear, which is not built yet. QA sets it.
        /// </summary>
        public const int RECRUIT_SPEND_PERCENT = 35;

        /// <summary>The share of the recruiting gold a typical player spends on XP; the rest goes on rethrows.</summary>
        public const int DICE_XP_SPEND_PERCENT = 50;
    }
}
