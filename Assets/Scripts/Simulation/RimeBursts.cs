namespace Autobattler.Simulation
{
    /// <summary>
    /// Rime Burst and its branches. <see cref="Trigger"/> runs after the tick's damage has landed, so it follows the positions
    /// the tick ended with and never depends on the order units are checked in. A Rime Burst fires once a fight, the first tick a
    /// living enemy stands next to it (diagonals included), and freezes every enemy next to it. A Permafrost fires again for
    /// each new enemy next to it; a Glacial Wall's burst also freezes every enemy next to any ally in its row.
    /// </summary>
    internal static class RimeBursts
    {
        public static void Trigger(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                UnitPassive passive = unit.Definition.Passive;
                if (!PassiveFamily.Bursts(passive) || !IsUp(unit) || unit.PassiveSpent || !IsTriggered(state, unit))
                {
                    continue;
                }

                foreach (BattleUnit enemy in state.Units)
                {
                    if (IsUp(enemy) && enemy.Team != unit.Team && IsInBurst(state, unit, enemy))
                    {
                        Freeze(state, unit, enemy);
                    }
                }

                unit.PassiveSpent = !PassiveFamily.BurstsForEachEnemy(passive);
            }
        }

        /// <summary>Base: any enemy is next to it. Permafrost: an enemy is next to it for the first time this fight.</summary>
        private static bool IsTriggered(BattleState state, BattleUnit unit)
        {
            bool eachEnemy = PassiveFamily.BurstsForEachEnemy(unit.Definition.Passive);
            bool triggered = false;
            foreach (BattleUnit enemy in state.Units)
            {
                if (IsUp(enemy) && enemy.Team != unit.Team && IsNextTo(unit, enemy))
                {
                    triggered |= !eachEnemy || unit.PassiveSeen.Add(enemy.Id);
                }
            }

            return triggered;
        }

        private static bool IsInBurst(BattleState state, BattleUnit unit, BattleUnit enemy)
        {
            if (IsNextTo(unit, enemy))
            {
                return true;
            }

            if (!PassiveFamily.BurstsAlongRow(unit.Definition.Passive))
            {
                return false;
            }

            foreach (BattleUnit ally in state.Units)
            {
                if (ally.Team == unit.Team && IsUp(ally) && ally.Cell.Row == unit.Cell.Row && IsNextTo(ally, enemy))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Freezes the enemy; a Shatter readies its double-damage hit, a Hoarfrost roots it for a while after the freeze ends.</summary>
        private static void Freeze(BattleState state, BattleUnit unit, BattleUnit enemy)
        {
            const int FREEZE = SimulationRules.RIME_BURST_FREEZE_TICKS;
            enemy.Status.Apply(StatusKind.Freeze, state.Tick, FREEZE);
            state.Emit(BattleEvent.StatusApplied(state.Tick, enemy.Id, unit.Id, StatusKind.Freeze, FREEZE));

            if (unit.Definition.Passive == UnitPassive.Shatter)
            {
                enemy.ShatterLastTick = state.Tick + FREEZE;
            }

            if (unit.Definition.Passive == UnitPassive.Hoarfrost)
            {
                const int ROOT = FREEZE + SimulationRules.HOARFROST_ROOT_TICKS;
                enemy.Status.Apply(StatusKind.Root, state.Tick, ROOT);
                state.Emit(BattleEvent.StatusApplied(state.Tick, enemy.Id, unit.Id, StatusKind.Root, ROOT));
            }
        }

        private static bool IsNextTo(BattleUnit unit, BattleUnit other)
        {
            return BattleGrid.Distance(unit.Cell, other.Cell) <= 1;
        }

        private static bool IsUp(BattleUnit unit)
        {
            return unit.IsAlive && unit.Hp > 0;
        }
    }
}
