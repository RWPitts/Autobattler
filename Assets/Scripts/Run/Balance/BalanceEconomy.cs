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
            var level = new PartyLevel();
            for (int earlier = 1; earlier < floor; earlier++)
            {
                level.AddXp(RunRules.FIGHT_XP);
            }

            return level.BoardSize;
        }

        /// <summary>The floors a group can appear on: its stage's floors for a normal group, the floors of its pool for an elite, the boss floor for the boss.</summary>
        public static IReadOnlyList<int> FloorsOf(EnemyGroup group)
        {
            var floors = new List<int>();
            switch (group.Kind)
            {
                case GroupKind.Boss:
                    floors.Add(RunRules.BOSS_FLOOR);
                    break;
                case GroupKind.Elite:
                    for (int floor = RunRules.ELITE_FIRST_FLOOR; floor <= RunRules.ELITE_LAST_FLOOR; floor++)
                    {
                        if (RunRules.EliteStageOfFloor(floor) == group.Stage)
                        {
                            floors.Add(floor);
                        }
                    }

                    break;
                default:
                    for (int floor = 1; floor <= RunRules.ACT_FLOORS; floor++)
                    {
                        if (RunRules.StageOfFloor(floor) == group.Stage)
                        {
                            floors.Add(floor);
                        }
                    }

                    break;
            }

            return floors;
        }

        /// <summary>The middle floor of the group's floors, where its gold and board size are measured.</summary>
        public static int ReferenceFloorOf(EnemyGroup group)
        {
            IReadOnlyList<int> floors = FloorsOf(group);
            return floors.Count == 0 ? RunRules.BOSS_FLOOR : floors[floors.Count / 2];
        }
    }
}
