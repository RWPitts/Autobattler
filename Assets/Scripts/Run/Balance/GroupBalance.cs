namespace Autobattler.Run
{
    /// <summary>
    /// How hard one enemy group is on one floor: the claims of the cheapest reference board that beats it, as a
    /// share of the claims a player is expected to have on that floor, and whether that share sits in the group's target band. The reference
    /// boards' units have the fight XP of a unit fielded since floor 1.
    /// </summary>
    public sealed class GroupBalance
    {
        public GroupBalance(EnemyGroup group, int floor, int expectedClaims, int boardSize, ReferenceWin win)
        {
            Group = group;
            Band = BalanceTargets.BandOf(BalanceTargets.TierOf(group));
            Floor = floor;
            ExpectedClaims = expectedClaims;
            BoardSize = boardSize;
            Win = win;
        }

        public EnemyGroup Group { get; }
        public BalanceBand Band { get; }
        public int Floor { get; }
        public int ExpectedClaims { get; }

        /// <summary>The most units a player without bought XP can place on the floor.</summary>
        public int BoardSize { get; }

        /// <summary>The cheapest reference board that beats the group, or null when none does.</summary>
        public ReferenceWin Win { get; }

        public bool IsBeatable => Win != null;

        /// <summary>The cheapest winning board's claims as a percentage of the expected claims, rounded.</summary>
        public int RatioPercent => Win == null
            ? BalanceRules.NO_WINNING_BOARD_PERCENT
            : (Win.Claims * RunRules.PERCENT + ExpectedClaims / 2) / ExpectedClaims;

        public bool IsInBand => IsBeatable && Band.Contains(RatioPercent);
    }
}
