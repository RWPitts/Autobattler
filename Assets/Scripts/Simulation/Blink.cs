namespace Autobattler.Simulation
{
    /// <summary>
    /// Blink (Wizard capstone): when a living enemy stands next to the Wizard, it teleports to the empty cell farthest from the
    /// enemies, then waits <see cref="SimulationRules.BLINK_WAIT_TICKS"/> before it may blink again. It runs after the tick's damage
    /// has landed, so it follows the positions the tick ended with. A Wizard that can't move (stunned, frozen or rooted) stays.
    /// </summary>
    internal static class Blink
    {
        public static void Check(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (!unit.HasCapstone(ClassCapstone.Blink) || !IsUp(unit) || state.Tick < unit.CapstoneReadyTick || !unit.Status.CanMove(state.Tick)
                    || unit.IsCharging || NearestEnemyDistance(state, unit, unit.Cell) > 1)
                {
                    continue;
                }

                Cell? cell = FarthestCell(state, unit);
                if (cell == null)
                {
                    continue;
                }

                Cell from = unit.Cell;
                state.Emit(BattleEvent.CapstoneFired(state.Tick, unit.Id, BattleEvent.NO_UNIT, ClassCapstone.Blink));
                state.Grid.Move(unit, cell.Value);
                state.Emit(BattleEvent.Moved(state.Tick, unit.Id, from, cell.Value, isTeleport: true));
                unit.CapstoneReadyTick = state.Tick + SimulationRules.BLINK_WAIT_TICKS;
            }
        }

        /// <summary>
        /// The empty cell whose nearest enemy is farthest away, when that is farther than from where the unit stands; ties go to the
        /// cell nearer its own side, then the lowest column. Null when no cell is better.
        /// </summary>
        private static Cell? FarthestCell(BattleState state, BattleUnit unit)
        {
            Cell? best = null;
            int bestDistance = NearestEnemyDistance(state, unit, unit.Cell);
            for (int row = 0; row < SimulationRules.ROWS; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    var cell = new Cell(column, row);
                    if (!state.Grid.IsFree(cell))
                    {
                        continue;
                    }

                    int distance = NearestEnemyDistance(state, unit, cell);
                    bool isTie = best != null && distance == bestDistance && BattleGrid.ForwardRank(unit.Team, cell) < BattleGrid.ForwardRank(unit.Team, best.Value);
                    if (distance > bestDistance || isTie)
                    {
                        best = cell;
                        bestDistance = distance;
                    }
                }
            }

            return best;
        }

        private static int NearestEnemyDistance(BattleState state, BattleUnit unit, Cell from)
        {
            int nearest = int.MaxValue;
            foreach (BattleUnit enemy in state.Units)
            {
                if (enemy.Team != unit.Team && IsUp(enemy))
                {
                    nearest = System.Math.Min(nearest, BattleGrid.Distance(from, enemy.Cell));
                }
            }

            return nearest;
        }

        private static bool IsUp(BattleUnit unit)
        {
            return unit.IsAlive && unit.Hp > 0;
        }
    }
}
