using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// How big and how strong an enemy group may be on a floor, so enemies grow in width and rank at the pace a player
    /// does. No enemy unit is more than <see cref="RANK_MARGIN"/> ranks above the rank a unit fielded and winning since
    /// floor 1 has on that floor (the expected-rank line of the balance report). A normal group never fields more units
    /// than a typical player's board size on that floor; elites and the boss may field <see cref="BOSS_AND_ELITE_EXTRA_UNITS"/> more.
    /// </summary>
    public static class EnemyLimits
    {
        public const int RANK_MARGIN = 2;
        public const int BOSS_AND_ELITE_EXTRA_UNITS = 2;

        /// <summary>The highest rank an enemy unit may have on a floor.</summary>
        public static int MaxRankOnFloor(int floor)
        {
            return Math.Min(SimulationRules.MAX_RANK, BalanceEconomy.FieldedUnitRankAtFloor(floor) + RANK_MARGIN);
        }

        /// <summary>The most units a group of this kind may field on a floor.</summary>
        public static int MaxUnitsOnFloor(GroupKind kind, int floor)
        {
            return BalanceEconomy.BoardSizeAtFloor(floor) + (kind == GroupKind.Normal ? 0 : BOSS_AND_ELITE_EXTRA_UNITS);
        }

        /// <summary>Everything the group breaks on any floor of its stage, one line each. Empty when it keeps to both limits everywhere.</summary>
        public static List<string> Violations(EnemyGroup group)
        {
            var violations = new List<string>();
            for (int floor = group.FirstFloor; floor <= group.LastFloor; floor++)
            {
                List<EnemyPlacement> present = group.PlacementsOn(floor);
                int maxUnits = MaxUnitsOnFloor(group.Kind, floor);
                if (present.Count > maxUnits)
                {
                    violations.Add(group.Id + " floor " + floor + ": " + present.Count + " units, at most " + maxUnits);
                }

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
