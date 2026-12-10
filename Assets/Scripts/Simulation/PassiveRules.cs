using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The questions the guard and Deadeye passives ask of the board: who guards a unit, and whether a shot is a Deadeye's
    /// execute. Each answer comes from the live state, so it follows units as they move and fall.
    /// </summary>
    internal static class PassiveRules
    {
        /// <summary>
        /// The guard that takes half of a hit aimed at <paramref name="victim"/>: of the living allies whose guard passive
        /// covers it, the nearest, then the first in unit order. Null when nothing guards the victim.
        /// </summary>
        public static BattleUnit FindGuard(BattleState state, BattleUnit victim)
        {
            BattleUnit best = null;
            foreach (BattleUnit candidate in state.Units)
            {
                if (candidate == victim || candidate.Team != victim.Team || !candidate.IsAlive || candidate.Hp <= 0
                    || !Covers(state, candidate, victim))
                {
                    continue;
                }

                if (best == null || BattleGrid.Distance(candidate.Cell, victim.Cell) < BattleGrid.Distance(best.Cell, victim.Cell))
                {
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>True when a Warden guarded the hit, so the attacker takes the guarded share back.</summary>
        public static bool ReturnsGuardedDamage(BattleUnit guard)
        {
            return guard.Definition.Passive == UnitPassive.Warden;
        }

        /// <summary>
        /// Whether a guard's passive covers the victim. Guard and Heartwood: it is the nearest living ally in front of the victim in its
        /// lane. Sentinel, Warden and Intercept: the victim stands in their back row. Bulwark and Stand Fast: the victim is behind it
        /// in its lane, at any distance. Rampart: that, or one of the 2 cells diagonally behind it.
        /// </summary>
        private static bool Covers(BattleState state, BattleUnit guard, BattleUnit victim)
        {
            int guardRank = BattleGrid.ForwardRank(guard.Team, guard.Cell);
            int victimRank = BattleGrid.ForwardRank(victim.Team, victim.Cell);
            bool sameLane = guard.Cell.Column == victim.Cell.Column;
            switch (guard.Definition.Passive)
            {
                case UnitPassive.Guard:
                case UnitPassive.Heartwood:
                    return sameLane && guardRank > victimRank && IsNearestInFront(state, guard, victim);
                case UnitPassive.Sentinel:
                case UnitPassive.Warden:
                case UnitPassive.Intercept:
                    return victimRank == 0;
                case UnitPassive.Bulwark:
                case UnitPassive.StandFast:
                    return sameLane && guardRank > victimRank;
                case UnitPassive.Rampart:
                    bool diagonallyBehind = Math.Abs(guard.Cell.Column - victim.Cell.Column) == 1 && victimRank == guardRank - 1;
                    return (sameLane && guardRank > victimRank) || diagonallyBehind;
                default:
                    return false;
            }
        }

        /// <summary>True when no living ally stands between the guard and the victim in their lane.</summary>
        private static bool IsNearestInFront(BattleState state, BattleUnit guard, BattleUnit victim)
        {
            int guardRank = BattleGrid.ForwardRank(guard.Team, guard.Cell);
            int victimRank = BattleGrid.ForwardRank(victim.Team, victim.Cell);
            foreach (BattleUnit other in state.Units)
            {
                if (other == guard || other == victim || other.Team != victim.Team || !other.IsAlive || other.Hp <= 0
                    || other.Cell.Column != victim.Cell.Column)
                {
                    continue;
                }

                int rank = BattleGrid.ForwardRank(other.Team, other.Cell);
                if (rank > victimRank && rank < guardRank)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>True when a Deadeye's basic attack hits an enemy below 30% of its max HP, so it deals double damage (integer math).</summary>
        public static bool IsDeadeyeExecute(BattleUnit attacker, BattleUnit target)
        {
            return PassiveFamily.HasDeadeye(attacker.Definition.Passive)
                   && target.Hp * 100 < target.MaxHp * SimulationRules.DEADEYE_BELOW_PERCENT;
        }
    }
}
