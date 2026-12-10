using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// How big and how strong an enemy group may be on a floor, so enemies grow in width and rank at the pace a player
    /// does. No enemy unit is more than <see cref="RANK_MARGIN"/> ranks above the rank a unit fielded and winning since
    /// floor 1 has on that floor (the expected-rank line of the balance report). A group never fields more units than
    /// <see cref="RunRules.EnemyUnitLimit"/>: the Act's board size, a little more for elites and the boss.
    /// </summary>
    public static class EnemyLimits
    {
        public const int RANK_MARGIN = 2;

        /// <summary>The highest rank an enemy unit may have on a floor.</summary>
        public static int MaxRankOnFloor(int floor)
        {
            return Math.Min(SimulationRules.MAX_RANK, BalanceEconomy.FieldedUnitRankAtFloor(floor) + RANK_MARGIN);
        }

        /// <summary>The most units a group of this kind may field on a floor.</summary>
        public static int MaxUnitsOnFloor(GroupKind kind, int floor)
        {
            return RunRules.EnemyUnitLimit(kind, RunRules.CURRENT_ACT);
        }

        /// <summary>Every unit the group fields above the rank limit on a floor of its stage, one line each (<see cref="EnemyGroup.PlacementsOn"/> already keeps to the unit limit). Empty when it keeps to the rank limit everywhere.</summary>
        public static List<string> Violations(EnemyGroup group)
        {
            var violations = new List<string>();
            for (int floor = group.FirstFloor; floor <= group.LastFloor; floor++)
            {
                List<EnemyPlacement> present = group.PlacementsOn(floor);
                int maxRank = MaxRankOnFloor(floor);
                foreach (EnemyPlacement placement in present)
                {
                    int rank = group.RankAt(placement, floor);
                    if (rank > maxRank)
                    {
                        violations.Add(group.Id + " floor " + floor + ": " + placement.UnitId + " at rank " + rank + ", at most " + maxRank);
                    }
                }
            }

            return violations;
        }
    }
}
