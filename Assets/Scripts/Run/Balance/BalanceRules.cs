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

        /// <summary>The share of a player's gold that ends up in units (the rest goes on rerolls, XP and spare copies).</summary>
        public const int UNIT_SPEND_PERCENT = 70;

        /// <summary>The ratio shown when no reference board beats a group.</summary>
        public const int NO_WINNING_BOARD_PERCENT = 999;
    }
}
