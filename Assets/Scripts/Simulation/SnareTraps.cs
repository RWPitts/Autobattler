using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// Snares (Ranger capstone): at the start of the fight each Snares Ranger sets <see cref="SimulationRules.SNARES_TRAP_COUNT"/> traps
    /// in the row just ahead of its team's frontmost unit: in its own lane and in the lane next to it nearer the centre (the lower
    /// column for a Ranger in the centre lane). A cell that is taken (a unit or a trap) or off the board gives way to the nearest empty
    /// cell in that row, the lower column on ties. The first enemy to arrive on a trap by a move of any kind (see
    /// <see cref="BattleGrid.OnArrived"/>) springs it: the trap is gone and the enemy is rooted for
    /// <see cref="SimulationRules.SNARES_ROOT_TICKS"/> unless it is immune. A trap outlives its Ranger.
    /// </summary>
    internal static class SnareTraps
    {
        private const int CENTRE_COLUMN = (SimulationRules.COLUMNS - 1) / 2;

        public static void Set(BattleState state)
        {
            if (!state.HasCapstone(ClassCapstone.Snares))
            {
                return;
            }

            foreach (BattleUnit unit in state.Units)
            {
                if (unit.HasCapstone(ClassCapstone.Snares))
                {
                    SetTraps(state, unit);
                }
            }

            if (state.Traps.Count > 0)
            {
                state.Grid.OnArrived += unit => Spring(state, unit);
            }
        }

        private static void SetTraps(BattleState state, BattleUnit ranger)
        {
            int row = TrapRow(state, ranger.Team);
            if (row < 0 || row >= SimulationRules.ROWS)
            {
                return;
            }

            int column = ranger.Cell.Column;
            int towardCentre = column < CENTRE_COLUMN ? 1 : -1;
            for (int i = 0; i < SimulationRules.SNARES_TRAP_COUNT; i++)
            {
                Cell? cell = NearestEmptyCell(state, new Cell(column + towardCentre * i, row));
                if (cell == null)
                {
                    return;
                }

                if (i == 0)
                {
                    state.Emit(BattleEvent.CapstoneFired(state.Tick, ranger.Id, BattleEvent.NO_UNIT, ClassCapstone.Snares));
                }

                state.Traps.Add(new SnareTrap(ranger, cell.Value));
                state.Emit(BattleEvent.TrapSet(state.Tick, ranger.Id, cell.Value));
            }
        }

        /// <summary>The row just ahead of the team's frontmost unit; off the board when that unit stands in the last row.</summary>
        private static int TrapRow(BattleState state, Team team)
        {
            int frontRank = -1;
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Team == team && unit.IsAlive)
                {
                    frontRank = Math.Max(frontRank, BattleGrid.ForwardRank(team, unit.Cell));
                }
            }

            int rank = frontRank + 1;
            return team == Team.TeamA ? rank : SimulationRules.ROWS - 1 - rank;
        }

        /// <summary>The wanted cell when it is empty; otherwise the empty cell in its row nearest to it, the lower column on ties. Null when the row is full.</summary>
        private static Cell? NearestEmptyCell(BattleState state, Cell wanted)
        {
            Cell? best = null;
            for (int column = 0; column < SimulationRules.COLUMNS; column++)
            {
                var cell = new Cell(column, wanted.Row);
                if (!IsEmpty(state, cell))
                {
                    continue;
                }

                if (best == null || Math.Abs(column - wanted.Column) < Math.Abs(best.Value.Column - wanted.Column))
                {
                    best = cell;
                }
            }

            return best;
        }

        private static bool IsEmpty(BattleState state, Cell cell)
        {
            if (!state.Grid.IsFree(cell))
            {
                return false;
            }

            foreach (SnareTrap trap in state.Traps)
            {
                if (trap.Cell == cell)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>An enemy of a trap's Ranger has arrived on its cell: the trap springs and roots it.</summary>
        private static void Spring(BattleState state, BattleUnit unit)
        {
            for (int i = 0; i < state.Traps.Count; i++)
            {
                SnareTrap trap = state.Traps[i];
                if (trap.Cell != unit.Cell || trap.Owner.Team == unit.Team)
                {
                    continue;
                }

                state.Traps.RemoveAt(i);
                state.Emit(BattleEvent.TrapSprung(state.Tick, unit.Id, trap.Owner.Id, trap.Cell));
                Immunities.TryApplyNow(state, trap.Owner, unit, StatusKind.Root, SimulationRules.SNARES_ROOT_TICKS);
                return;
            }
        }
    }
}
