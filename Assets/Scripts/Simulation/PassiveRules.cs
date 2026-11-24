namespace Autobattler.Simulation
{
    /// <summary>
    /// The questions the passives ask of the board: who guards a unit, who holds a Death Ward that is still ready,
    /// and when a Rage starts or ends. Each answer comes from the live state, so it follows units as they move and fall.
    /// </summary>
    internal static class PassiveRules
    {
        /// <summary>
        /// The Guard that takes half of a hit aimed at <paramref name="victim"/>: the nearest living ally in front of it in
        /// its lane, when that ally has the Guard passive. Null when nothing guards the victim.
        /// </summary>
        public static BattleUnit FindGuard(BattleState state, BattleUnit victim)
        {
            BattleUnit nearest = null;
            int victimRank = BattleGrid.ForwardRank(victim.Team, victim.Cell);

            foreach (BattleUnit candidate in state.Units)
            {
                if (candidate == victim || candidate.Team != victim.Team || !candidate.IsAlive || candidate.Hp <= 0
                    || candidate.Cell.Column != victim.Cell.Column)
                {
                    continue;
                }

                int rank = BattleGrid.ForwardRank(candidate.Team, candidate.Cell);
                if (rank > victimRank && (nearest == null || rank < BattleGrid.ForwardRank(nearest.Team, nearest.Cell)))
                {
                    nearest = candidate;
                }
            }

            return nearest != null && nearest.Definition.Passive == UnitPassive.Guard ? nearest : null;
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
