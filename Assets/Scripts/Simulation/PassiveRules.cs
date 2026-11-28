using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The questions the passives ask of the board: who guards a unit, who holds a Death Ward that is still ready,
    /// and when a Rage starts or ends. Each answer comes from the live state, so it follows units as they move and fall.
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
        /// Whether a guard's passive covers the victim. Guard: it is the nearest living ally in front of the victim in its
        /// lane. Sentinel and Warden: the victim stands in their back row. Bulwark: the victim is behind it in its lane, at
        /// any distance. Rampart: that, or one of the 2 cells diagonally behind it.
        /// </summary>
        private static bool Covers(BattleState state, BattleUnit guard, BattleUnit victim)
        {
            int guardRank = BattleGrid.ForwardRank(guard.Team, guard.Cell);
            int victimRank = BattleGrid.ForwardRank(victim.Team, victim.Cell);
            bool sameLane = guard.Cell.Column == victim.Cell.Column;
            switch (guard.Definition.Passive)
            {
                case UnitPassive.Guard:
                    return sameLane && guardRank > victimRank && IsNearestInFront(state, guard, victim);
                case UnitPassive.Sentinel:
                case UnitPassive.Warden:
                    return victimRank == 0;
                case UnitPassive.Bulwark:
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

        /// <summary>The first unit (lowest id) of the victim's team, the victim included, whose Death Ward is ready. Null when there is none.</summary>
        public static BattleUnit FindReadyDeathWard(BattleState state, BattleUnit victim)
        {
            foreach (BattleUnit candidate in state.Units)
            {
                if (candidate.Team == victim.Team && candidate.IsAlive && candidate.Hp > 0
                    && candidate.Definition.Passive == UnitPassive.DeathWard && !candidate.PassiveSpent)
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>True when a Deadeye's basic attack hits an enemy below 30% of its max HP, so it deals double damage (integer math).</summary>
        public static bool IsDeadeyeExecute(BattleUnit attacker, BattleUnit target)
        {
            return attacker.Definition.Passive == UnitPassive.Deadeye
                   && target.Hp * 100 < target.MaxHp * SimulationRules.DEADEYE_BELOW_PERCENT;
        }

        /// <summary>
        /// Rime Burst: the first tick a living enemy stands next to a living unit with the passive (diagonals included),
        /// every such enemy is frozen. It happens once per unit per fight, after the tick's damage has landed, so it
        /// follows the positions the tick ended with and never depends on the order units are checked in.
        /// </summary>
        public static void TriggerRimBursts(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Definition.Passive != UnitPassive.RimBurst || !unit.IsAlive || unit.Hp <= 0 || unit.PassiveSpent)
                {
                    continue;
                }

                bool burst = false;
                foreach (BattleUnit enemy in state.Units)
                {
                    if (!enemy.IsAlive || enemy.Hp <= 0 || enemy.Team == unit.Team || BattleGrid.Distance(unit.Cell, enemy.Cell) > 1)
                    {
                        continue;
                    }

                    burst = true;
                    enemy.Status.Apply(StatusKind.Freeze, state.Tick, SimulationRules.RIME_BURST_FREEZE_TICKS);
                    state.Emit(BattleEvent.StatusApplied(state.Tick, enemy.Id, unit.Id, StatusKind.Freeze, SimulationRules.RIME_BURST_FREEZE_TICKS));
                }

                unit.PassiveSpent = burst;
            }
        }

        /// <summary>Reports every unit whose Rage began or ended since the last report.</summary>
        public static void AnnounceRage(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Definition.Passive != UnitPassive.Rage || !unit.IsAlive || unit.Hp <= 0 || unit.IsEnraged == unit.RageAnnounced)
                {
                    continue;
                }

                unit.RageAnnounced = unit.IsEnraged;
                state.Emit(unit.RageAnnounced ? BattleEvent.RageStarted(state.Tick, unit.Id) : BattleEvent.RageEnded(state.Tick, unit.Id));
            }
        }
    }
}
