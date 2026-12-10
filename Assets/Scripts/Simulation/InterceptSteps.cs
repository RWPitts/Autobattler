namespace Autobattler.Simulation
{
    /// <summary>
    /// Intercept: when an enemy reaches its team's back row, the Intercept steps into the empty cell next to that enemy nearest to
    /// itself, every <see cref="SimulationRules.INTERCEPT_WAIT_TICKS"/> at most. It answers each enemy once a fight: an enemy it
    /// already stands next to needs no step; one that arrives while it waits, or with no free cell beside it, is answered once it
    /// can be. A unit that can't move (stunned, frozen or rooted) doesn't step. Runs after the tick's effects have landed.
    /// </summary>
    internal static class InterceptSteps
    {
        public static void Check(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Definition.Passive == UnitPassive.Intercept && IsUp(unit) && state.Tick >= unit.PassiveReadyTick
                    && unit.Status.CanMove(state.Tick) && !unit.IsCharging)
                {
                    Answer(state, unit);
                }
            }
        }

        private static void Answer(BattleState state, BattleUnit unit)
        {
            foreach (BattleUnit enemy in state.Units)
            {
                if (!IsUp(enemy) || enemy.Team == unit.Team || !BackRowWatch.IsInBackRow(unit.Team, enemy.Cell) || unit.PassiveSeen.Contains(enemy.Id))
                {
                    continue;
                }

                if (BattleGrid.Distance(unit.Cell, enemy.Cell) <= 1)
                {
                    unit.PassiveSeen.Add(enemy.Id);
                    continue;
                }

                Cell? cell = state.Grid.FreeCellNextTo(enemy.Cell, unit.Cell);
                if (cell == null)
                {
                    continue;
                }

                unit.PassiveSeen.Add(enemy.Id);
                Cell from = unit.Cell;
                state.Grid.Move(unit, cell.Value);
                state.Emit(BattleEvent.Moved(state.Tick, unit.Id, from, cell.Value));
                unit.PassiveReadyTick = state.Tick + SimulationRules.INTERCEPT_WAIT_TICKS;
                return;
            }
        }

        private static bool IsUp(BattleUnit unit)
        {
            return unit.IsAlive && unit.Hp > 0;
        }
    }
}
