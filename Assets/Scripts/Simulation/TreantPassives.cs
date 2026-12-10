namespace Autobattler.Simulation
{
    /// <summary>
    /// The level-14 treants' passives. A Snaring Roots treant roots the first living enemy that stands next to it (diagonals
    /// included), once a fight, checked after the tick's damage like a Rime Burst. A Heartwood oak that falls heals every living
    /// ally in its lane a share of that ally's own max HP (see <see cref="SimulationRules.HEARTWOOD_HEAL_PERCENT"/>).
    /// </summary>
    internal static class TreantPassives
    {
        public static void TriggerSnares(BattleState state)
        {
            foreach (BattleUnit treant in state.Units)
            {
                if (treant.Definition.Passive != UnitPassive.SnaringRoots || treant.PassiveSpent || !IsUp(treant))
                {
                    continue;
                }

                BattleUnit enemy = FirstEnemyNextTo(state, treant);
                if (enemy != null)
                {
                    treant.PassiveSpent = true;
                    Immunities.TryApplyNow(state, treant, enemy, StatusKind.Root, SimulationRules.SNARING_ROOT_TICKS);
                }
            }
        }

        /// <summary>A unit has just fallen and left the board: a Heartwood oak heals its lane.</summary>
        public static void OnFallen(BattleState state, PendingEffects pending, BattleUnit fallen)
        {
            if (fallen.Definition.Passive != UnitPassive.Heartwood)
            {
                return;
            }

            foreach (BattleUnit ally in state.Units)
            {
                if (ally != fallen && ally.Team == fallen.Team && IsUp(ally) && ally.Cell.Column == fallen.Cell.Column)
                {
                    pending.HealNow(fallen, ally, ally.MaxHp * SimulationRules.HEARTWOOD_HEAL_PERCENT / 100);
                }
            }
        }

        /// <summary>The first living enemy, in unit order, next to the unit; null with none.</summary>
        private static BattleUnit FirstEnemyNextTo(BattleState state, BattleUnit unit)
        {
            foreach (BattleUnit enemy in state.Units)
            {
                if (enemy.Team != unit.Team && IsUp(enemy) && BattleGrid.Distance(unit.Cell, enemy.Cell) <= 1)
                {
                    return enemy;
                }
            }

            return null;
        }

        private static bool IsUp(BattleUnit unit)
        {
            return unit.IsAlive && unit.Hp > 0;
        }
    }
}
