using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Measures how hard enemy groups are with the reference boards (see <see cref="ReferenceArchetype"/>).</summary>
    public sealed class GroupBalanceChecker
    {
        private readonly BalanceFights fights;

        public GroupBalanceChecker(BalanceFights fights)
        {
            this.fights = fights;
        }

        /// <summary>Measures one group at its reference floor.</summary>
        public GroupBalance Check(EnemyGroup group)
        {
            return Check(group, BalanceEconomy.ReferenceFloorOf(group));
        }

        /// <summary>Measures one group on a given floor: the gold and board size a player has there.</summary>
        public GroupBalance Check(EnemyGroup group, int floor)
        {
            int boardSize = BalanceEconomy.BoardSizeAtFloor(floor);
            ReferenceWin win = CheapestWin(fights.EnemyTeam(group), boardSize);
            return new GroupBalance(group, floor, BalanceEconomy.UnitGoldAtFloor(floor), boardSize, win);
        }

        /// <summary>The group's ratio in percent on a given floor (see <see cref="GroupBalance.RatioPercent"/>).</summary>
        public int RatioAtFloor(EnemyGroup group, int floor)
        {
            return Check(group, floor).RatioPercent;
        }

        public List<GroupBalance> CheckAll(EnemyGroupCatalog groups)
        {
            var results = new List<GroupBalance>();
            foreach (EnemyGroup group in groups.Groups)
            {
                results.Add(Check(group));
            }

            return results;
        }

        /// <summary>The cheapest board, over every archetype's purchase path, that wins a majority of the trials. Null when none does.</summary>
        public ReferenceWin CheapestWin(TeamSetup enemy, int boardSize)
        {
            ReferenceWin best = null;
            foreach (ReferenceArchetype archetype in ReferenceArchetype.All)
            {
                foreach (BoardUnit[] board in archetype.PurchasePath(fights.Catalog, boardSize))
                {
                    var candidate = new ReferenceWin(archetype, board);
                    if (best != null && candidate.Gold >= best.Gold)
                    {
                        break;
                    }

                    if (fights.Beats(board, enemy))
                    {
                        best = candidate;
                        break;
                    }
                }
            }

            return best;
        }
    }
}
