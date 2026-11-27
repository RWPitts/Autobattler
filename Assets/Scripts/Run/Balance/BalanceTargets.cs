using System;

namespace Autobattler.Run
{
    /// <summary>The target bands of the enemy groups (the ratio of the cheapest winning board's gold to the expected unit gold).</summary>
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
    }
}
