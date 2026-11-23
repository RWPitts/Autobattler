namespace Autobattler.Run
{
    /// <summary>
    /// How hard one enemy group is: the gold of the cheapest reference board that beats it, as a share of the unit gold a
    /// player has at the group's reference floor, and whether that share sits in the group's target band.
    /// </summary>
    public sealed class GroupBalance
    {
        public GroupBalance(EnemyGroup group, int referenceFloor, int expectedUnitGold, int boardSize, ReferenceWin win)
        {
            Group = group;
            Band = BalanceTargets.BandOf(BalanceTargets.TierOf(group));
            ReferenceFloor = referenceFloor;
            ExpectedUnitGold = expectedUnitGold;
            BoardSize = boardSize;
            Win = win;
        }

        public EnemyGroup Group { get; }
        public BalanceBand Band { get; }
        public int ReferenceFloor { get; }
        public int ExpectedUnitGold { get; }

        /// <summary>The most units a player without bought XP can place on the reference floor.</summary>
        public int BoardSize { get; }

        /// <summary>The cheapest reference board that beats the group, or null when none does.</summary>
        public ReferenceWin Win { get; }

        public bool IsBeatable => Win != null;

        /// <summary>The cheapest winning board's gold as a percentage of the expected unit gold, rounded.</summary>
        public int RatioPercent => Win == null
            ? BalanceRules.NO_WINNING_BOARD_PERCENT
            : (Win.Gold * RunRules.PERCENT + ExpectedUnitGold / 2) / ExpectedUnitGold;

        public bool IsInBand => IsBeatable && Band.Contains(RatioPercent);
    }
}
