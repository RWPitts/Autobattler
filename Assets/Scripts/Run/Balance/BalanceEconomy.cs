using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// What a typical player has to spend on units on a floor: the gold of the run so far (every earlier floor a won
    /// fight) times <see cref="BalanceRules.UNIT_SPEND_PERCENT"/>, and the board size of a player who never buys XP.
    /// </summary>
    public static class BalanceEconomy
    {
        /// <summary>The starting gold plus the income of every fight before this floor, all won.</summary>
        public static int GoldBeforeFloor(int floor)
        {
            int gold = RunRules.STARTING_GOLD;
            for (int earlier = 1; earlier < floor; earlier++)
            {
                gold += RunRules.FightGold(earlier, FightOutcome.Win);
            }

            return gold;
        }

        /// <summary>The share of that gold spent on units.</summary>
        public static int UnitGoldAtFloor(int floor)
        {
            return GoldBeforeFloor(floor) * BalanceRules.UNIT_SPEND_PERCENT / RunRules.PERCENT;
        }

        /// <summary>The board size a player has on this floor with only the XP of the fights before it.</summary>
        public static int BoardSizeAtFloor(int floor)
        {
            return RunRules.BoardSize(PartyLevelAtFloor(floor));
        }

        /// <summary>The party level a player has on this floor with only the XP of the fights before it (it sets the board size and the shop odds).</summary>
        public static int PartyLevelAtFloor(int floor)
        {
            var level = new PartyLevel();
            for (int earlier = 1; earlier < floor; earlier++)
            {
                level.AddXp(RunRules.FIGHT_XP);
            }

            return level.Level;
        }

        /// <summary>The XP a unit fielded for every earlier floor, each a won fight, has earned in fights on this floor.</summary>
        public static int FightXpBeforeFloor(int floor)
        {
            return (floor - 1) * BalanceRules.WON_FIGHT_UNIT_XP;
        }

        /// <summary>The rank of a unit that has been fielded and won since floor 1, on this floor (no training copies).</summary>
        public static int FieldedUnitRankAtFloor(int floor)
        {
            return UnitXp.RankFor(FightXpBeforeFloor(floor));
        }

        /// <summary>
        /// The floors a group is measured on: the first and the last floor of its stage (a boss has one floor). Its ratio
        /// must sit in its band on both.
        /// </summary>
        public static IReadOnlyList<int> MeasuredFloorsOf(EnemyGroup group)
        {
            return group.FirstFloor == group.LastFloor
                ? new[] { group.FirstFloor }
                : new[] { group.FirstFloor, group.LastFloor };
        }
    }
}
