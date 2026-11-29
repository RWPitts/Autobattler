using System;

namespace Autobattler.Run
{
    /// <summary>
    /// The targets of the enemy groups: the bands of the ratio of the cheapest winning board's tier points to the
    /// expected tier points, and the win and draw shares the Dice boards must reach against them (the imperfect board check).
    /// </summary>
    public static class BalanceTargets
    {
        private static readonly BalanceBand[] BANDS =
        {
            new BalanceBand(BalanceTier.Early, 20, 55),
            new BalanceBand(BalanceTier.Mid, 40, 75),
            new BalanceBand(BalanceTier.Late, 65, 90),
            new BalanceBand(BalanceTier.Elite, 85, 110),
            new BalanceBand(BalanceTier.Boss, 95, 115),
        };

        private const int EARLY_MIN_WIN_PERCENT = 75;
        private const int MID_MIN_WIN_PERCENT = 50;
        private const int LATE_MIN_WIN_PERCENT = 35;
        private const int EARLY_ELITE_MIN_WIN_PERCENT = 25;
        private const int ELITE_MIN_WIN_PERCENT = 20;
        private const int BOSS_MIN_WIN_PERCENT = 20;
        private const int MAX_DRAW_PERCENT = 10;
        private const int BOSS_MAX_DRAW_PERCENT = 15;

        public static BalanceBand BandOf(BalanceTier tier)
        {
            return BANDS[(int)tier];
        }

        /// <summary>The tier of a group: its stage for a normal group, Elite or Boss for the others.</summary>
        public static BalanceTier TierOf(EnemyGroup group)
        {
            switch (group.Kind)
            {
                case GroupKind.Boss:
                    return BalanceTier.Boss;
                case GroupKind.Elite:
                    return BalanceTier.Elite;
                default:
                    return (BalanceTier)Enum.Parse(typeof(BalanceTier), group.Stage.ToString());
            }
        }

        /// <summary>The share of the random boards' fights that must be won against the group (the imperfect board check).</summary>
        public static int MinimumWinPercent(EnemyGroup group)
        {
            switch (group.Kind)
            {
                case GroupKind.Boss:
                    return BOSS_MIN_WIN_PERCENT;
                case GroupKind.Elite:
                    return group.Stage == GroupStage.Early ? EARLY_ELITE_MIN_WIN_PERCENT : ELITE_MIN_WIN_PERCENT;
                default:
                    switch (group.Stage)
                    {
                        case GroupStage.Early:
                            return EARLY_MIN_WIN_PERCENT;
                        case GroupStage.Mid:
                            return MID_MIN_WIN_PERCENT;
                        default:
                            return LATE_MIN_WIN_PERCENT;
                    }
            }
        }

        /// <summary>The most of the random boards' fights against the group that may end in a draw.</summary>
        public static int MaxDrawPercent(EnemyGroup group)
        {
            return group.Kind == GroupKind.Boss ? BOSS_MAX_DRAW_PERCENT : MAX_DRAW_PERCENT;
        }
    }
}
