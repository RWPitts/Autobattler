using System;

namespace Autobattler.Simulation
{
    /// <summary>Finds the living enemy nearest a unit's target, for gear arcs and splashes and a move's arc.</summary>
    internal static class NearestEnemy
    {
        /// <summary>
        /// The living enemy of <paramref name="unit"/> nearest <paramref name="target"/> (Chebyshev distance), other than the
        /// target, within <paramref name="range"/> of it and passing <paramref name="accepts"/> if given; ties to the lowest id,
        /// null with none.
        /// </summary>
        public static BattleUnit Besides(BattleState state, BattleUnit unit, BattleUnit target, int range, Func<BattleUnit, bool> accepts = null)
        {
            BattleUnit nearest = null;
            int nearestDistance = range + 1;
            foreach (BattleUnit other in state.Units)
            {
                if (other == target || !IsLiving(unit, other) || (accepts != null && !accepts(other)))
                {
                    continue;
                }

                int distance = BattleGrid.Distance(target.Cell, other.Cell);
                if (distance < nearestDistance)
                {
                    nearest = other;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        /// <summary>Whether <paramref name="other"/> is a living enemy of <paramref name="unit"/>.</summary>
        public static bool IsLiving(BattleUnit unit, BattleUnit other)
        {
            return other.Team != unit.Team && GearTriggers.IsUp(other);
        }
    }
}
