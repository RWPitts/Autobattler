using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The imperfect board check: the early game must be won most of the time even with semi-bad choices. On each measured
    /// floor every group is fought by the <see cref="BalanceRules.RANDOM_BOARDS"/> <see cref="DiceBoards"/> of the floor, each in the
    /// <see cref="BalanceRules.TRIALS"/> trial formations, and must be won at least its minimum share of those fights with
    /// at most its share of draws. Every group on a floor meets the same boards.
    /// </summary>
    public sealed class RandomBoardCheck
    {
        private readonly BalanceFights fights;
        private readonly DiceBoards diceBoards;

        public RandomBoardCheck(BalanceFights fights)
        {
            this.fights = fights;
            diceBoards = new DiceBoards(fights.Catalog);
        }

        /// <summary>Every group of the catalog on each of its measured floors, in catalog order.</summary>
        public List<RandomBoardResult> CheckAll(EnemyGroupCatalog groups)
        {
            var results = new List<RandomBoardResult>();
            foreach (EnemyGroup group in groups.Groups)
            {
                foreach (int floor in BalanceEconomy.MeasuredFloorsOf(group))
                {
                    results.Add(Check(group, floor));
                }
            }

            return results;
        }

        /// <summary>The random boards of the floor against the group as it is on that floor.</summary>
        public RandomBoardResult Check(EnemyGroup group, int floor)
        {
            TeamSetup enemy = fights.EnemyTeam(group, floor);
            int wins = 0;
            int draws = 0;
            int fought = 0;
            foreach (BoardUnit[] board in diceBoards.BoardsOn(floor))
            {
                TrialTally tally = fights.Fight(board, enemy);
                wins += tally.Wins;
                draws += tally.Draws;
                fought += tally.Wins + tally.Draws + tally.Losses;
            }

            return new RandomBoardResult(group, floor, wins, draws, fought, BalanceTargets.MinimumWinPercent(group), BalanceTargets.MaxDrawPercent(group));
        }
    }

    /// <summary>How the Dice boards of a floor fared against one group, against the group's targets.</summary>
    public sealed class RandomBoardResult
    {
        public RandomBoardResult(EnemyGroup group, int floor, int wins, int draws, int fights, int minWinPercent, int maxDrawPercent)
        {
            Group = group;
            Floor = floor;
            Wins = wins;
            Draws = draws;
            Fights = fights;
            MinWinPercent = minWinPercent;
            MaxDrawPercent = maxDrawPercent;
        }

        public EnemyGroup Group { get; }
        public int Floor { get; }
        public int Wins { get; }
        public int Draws { get; }

        /// <summary>Every trial of every board: <see cref="BalanceRules.RANDOM_BOARDS"/> x <see cref="BalanceRules.TRIALS"/>.</summary>
        public int Fights { get; }

        public int MinWinPercent { get; }
        public int MaxDrawPercent { get; }

        /// <summary>The share of the fights won, rounded to the nearest percent (for display; <see cref="Passes"/> compares exactly).</summary>
        public int WinPercent => RoundedPercent(Wins);

        /// <summary>The share of the fights drawn, rounded to the nearest percent.</summary>
        public int DrawPercent => RoundedPercent(Draws);

        public bool WinsEnough => Wins * RunRules.PERCENT >= MinWinPercent * Fights;
        public bool DrawsFewEnough => Draws * RunRules.PERCENT <= MaxDrawPercent * Fights;
        public bool Passes => WinsEnough && DrawsFewEnough;

        private int RoundedPercent(int count)
        {
            return Fights == 0 ? 0 : (count * RunRules.PERCENT + Fights / 2) / Fights;
        }
    }
}
