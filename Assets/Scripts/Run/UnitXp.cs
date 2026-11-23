using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The rank and XP arithmetic of owned units, in whole numbers. A unit needs 4 + 3 x (rank - 1) XP to get from its
    /// rank to the next; XP that overflows carries into the next rank, and nothing is kept at the maximum rank.
    /// </summary>
    public static class UnitXp
    {
        /// <summary>The XP a unit needs to go from this rank to the next; 0 at the maximum rank.</summary>
        public static int ToNextRank(int rank)
        {
            return rank >= SimulationRules.MAX_RANK ? 0 : RunRules.RANK_XP_BASE + RunRules.RANK_XP_STEP * (rank - 1);
        }

        /// <summary>The XP it takes to climb from rank 1 to this rank.</summary>
        public static int ToReachRank(int rank)
        {
            int total = 0;
            for (int r = 1; r < rank; r++)
            {
                total += ToNextRank(r);
            }

            return total;
        }

        /// <summary>All the XP a unit stands for: what it took to reach its rank plus the XP it has toward the next.</summary>
        public static int Total(int rank, int xp)
        {
            return ToReachRank(rank) + xp;
        }

        /// <summary>The rank and the XP toward the next rank after gaining XP, carrying any overflow upward.</summary>
        public static (int Rank, int Xp) Advance(int rank, int xp, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            xp += amount;
            while (rank < SimulationRules.MAX_RANK && xp >= ToNextRank(rank))
            {
                xp -= ToNextRank(rank);
                rank++;
            }

            return (rank, rank >= SimulationRules.MAX_RANK ? 0 : xp);
        }

        /// <summary>The rank of a unit that has earned this much XP in all, starting from rank 1.</summary>
        public static int RankFor(int totalXp)
        {
            return Advance(1, 0, totalXp).Rank;
        }

        /// <summary>What selling a unit of this catalog price and rank returns: price x (rank + 3) / 4, rounded down.</summary>
        public static int SellPrice(int price, int rank)
        {
            return price * (rank + RunRules.SELL_RANK_OFFSET) / RunRules.SELL_RANK_DIVISOR;
        }
    }
}
