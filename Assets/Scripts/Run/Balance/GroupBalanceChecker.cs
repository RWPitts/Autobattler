using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Measures how hard enemy groups are with the reference boards (see <see cref="ReferenceArchetype"/>).</summary>
    public sealed class GroupBalanceChecker
    {
        private readonly BalanceFights fights;
        private readonly DiceBoards diceBoards;

        public GroupBalanceChecker(BalanceFights fights)
        {
            this.fights = fights;
            diceBoards = new DiceBoards(fights.Catalog);
        }

        /// <summary>Measures one group on a given floor: the group's ranks, and the tier points, board size and fight XP a player has there.</summary>
        public GroupBalance Check(EnemyGroup group, int floor)
        {
            int boardSize = BalanceEconomy.BoardSizeAtFloor(floor);
            ReferenceWin win = CheapestWin(fights.EnemyTeam(group, floor), boardSize, BalanceEconomy.FightXpBeforeFloor(floor));
            return new GroupBalance(group, floor, diceBoards.TierPointsAtFloor(floor), boardSize, win);
        }

        /// <summary>The group's ratio in percent on a given floor (see <see cref="GroupBalance.RatioPercent"/>).</summary>
        public int RatioAtFloor(EnemyGroup group, int floor)
        {
            return Check(group, floor).RatioPercent;
        }

        /// <summary>Every group on the first and the last floor of its stage (one entry for a boss), in catalog order.</summary>
        public List<GroupBalance> CheckAll(EnemyGroupCatalog groups)
        {
            var results = new List<GroupBalance>();
            foreach (EnemyGroup group in groups.Groups)
            {
                foreach (int floor in BalanceEconomy.MeasuredFloorsOf(group))
                {
                    results.Add(Check(group, floor));
                }
            }

            return results;
        }

        /// <summary>The cheapest board, over every archetype's purchase path, that wins a majority of the trials. Null when none does.</summary>
        public ReferenceWin CheapestWin(TeamSetup enemy, int boardSize, int fightXp)
        {
            ReferenceWin best = null;
            foreach (ReferenceArchetype archetype in ReferenceArchetype.All)
            {
                foreach (BoardUnit[] board in archetype.PurchasePath(fights.Catalog, boardSize, fightXp))
                {
                    var candidate = new ReferenceWin(archetype, board);
                    if (best != null && candidate.TierPoints >= best.TierPoints)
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
