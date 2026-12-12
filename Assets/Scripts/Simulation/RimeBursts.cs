namespace Autobattler.Simulation
{
    /// <summary>
    /// Rime Burst and its branches. <see cref="Trigger"/> runs after the tick's damage has landed, so it follows the positions
    /// the tick ended with and never depends on the order units are checked in. A Rime Burst fires once a fight, the first tick a
    /// living enemy stands next to it (diagonals included), and freezes every enemy next to it. A Permafrost fires again for
    /// each new enemy next to it; a Glacial Wall's burst also freezes every enemy next to any ally in its row. An Ice Armor's burst
    /// also shields it; a Cold Snap's fires again each time an ally in its row falls (see <see cref="OnFallen"/>). With Twin Cast,
    /// each burst fires a second time when its freeze ends, at <see cref="SimulationRules.TWIN_CAST_POWER_PERCENT"/> power: a second
    /// freeze (and shield or root) at half, on the enemies in the burst then.
    /// </summary>
    internal static class RimeBursts
    {
        public static void Trigger(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                UnitPassive passive = unit.Definition.Passive;
                if (PassiveFamily.Bursts(passive) && IsUp(unit) && unit.TwinBurstTick == state.Tick)
                {
                    Burst(state, unit, SimulationRules.TWIN_CAST_POWER_PERCENT);
                }

                if (!PassiveFamily.Bursts(passive) || !IsUp(unit) || unit.PassiveSpent || !IsTriggered(state, unit))
                {
                    continue;
                }

                Burst(state, unit);
                unit.PassiveSpent = !PassiveFamily.BurstsForEachEnemy(passive);
            }
        }

        /// <summary>A living Cold Snap in the fallen ally's row bursts again, whether or not its once-a-fight burst is spent.</summary>
        public static void OnFallen(BattleState state, BattleUnit fallen)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit != fallen && unit.Team == fallen.Team && IsUp(unit) && unit.Definition.Passive == UnitPassive.ColdSnap
                    && unit.Cell.Row == fallen.Cell.Row)
                {
                    Burst(state, unit);
                }
            }
        }

        /// <summary>
        /// Freezes every enemy in the burst; an Ice Armor also shields itself for a share of its max HP. A full-power Twin Cast burst
        /// sets its second burst for when the freeze ends.
        /// </summary>
        private static void Burst(BattleState state, BattleUnit unit, int powerPercent = 100)
        {
            foreach (BattleUnit enemy in state.Units)
            {
                if (IsUp(enemy) && enemy.Team != unit.Team && IsInBurst(state, unit, enemy))
                {
                    Freeze(state, unit, enemy, powerPercent);
                }
            }

            if (powerPercent == 100 && unit.HasCapstone(ClassCapstone.TwinCast))
            {
                unit.TwinBurstTick = state.Tick + SimulationRules.RIME_BURST_FREEZE_TICKS;
                state.Emit(BattleEvent.CapstoneFired(state.Tick, unit.Id, BattleEvent.NO_UNIT, ClassCapstone.TwinCast));
            }

            if (unit.Definition.Passive == UnitPassive.IceArmor)
            {
                int amount = unit.MaxHp * SimulationRules.ICE_ARMOR_SHIELD_PERCENT / 100 * powerPercent / 100;
                unit.AddShield(amount, state.Tick, unit);
                state.Emit(BattleEvent.ShieldApplied(state.Tick, unit.Id, unit.Id, amount));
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
        private static void Freeze(BattleState state, BattleUnit unit, BattleUnit enemy, int powerPercent)
        {
            int freeze = SimulationRules.RIME_BURST_FREEZE_TICKS * powerPercent / 100;
            bool frozen = Immunities.TryApplyNow(state, unit, enemy, StatusKind.Freeze, freeze);
            if (frozen && unit.Definition.Passive == UnitPassive.Shatter)
            {
                enemy.ShatterLastTick = state.Tick + freeze;
            }

            if (unit.Definition.Passive == UnitPassive.Hoarfrost)
            {
                Immunities.TryApplyNow(state, unit, enemy, StatusKind.Root, freeze + SimulationRules.HOARFROST_ROOT_TICKS * powerPercent / 100);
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
