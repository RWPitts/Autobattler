using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The board: who stands where, plus the geometry helpers. Everything that has to break a tie does it
    /// relative to the unit's forward direction (toward the enemy half) and the absolute column, so a setup
    /// reflected across the midline plays out as an exact mirror.
    /// </summary>
    internal sealed class BattleGrid
    {
        public const int NEIGHBOUR_COUNT = 8;

        // Neighbour order, seen from a unit's own side: forward-left, forward, forward-right, left, right,
        // back-left, back, back-right.
        private static readonly int[] NEIGHBOUR_COLUMN_STEPS = { -1, 0, 1, -1, 1, -1, 0, 1 };
        private static readonly int[] NEIGHBOUR_FORWARD_STEPS = { 1, 1, 1, 0, 0, -1, -1, -1 };

        private readonly BattleUnit[] occupants = new BattleUnit[SimulationRules.COLUMNS * SimulationRules.ROWS];

        /// <summary>A unit has just been moved onto a cell (a step, a charge, a leap, a push, a teleport); not a swap, a placement or a summon.</summary>
        public event Action<BattleUnit> OnArrived;

        public bool IsFree(Cell cell)
        {
            return occupants[IndexOf(cell)] == null;
        }

        public void Place(BattleUnit unit)
        {
            occupants[IndexOf(unit.Cell)] = unit;
        }

        public void Move(BattleUnit unit, Cell destination)
        {
            occupants[IndexOf(unit.Cell)] = null;
            occupants[IndexOf(destination)] = unit;
            unit.Cell = destination;
            OnArrived?.Invoke(unit);
        }

        /// <summary>The empty cell next to <paramref name="around"/> (diagonals included) nearest to <paramref name="from"/>; null when none is free.</summary>
        public Cell? FreeCellNextTo(Cell around, Cell from)
        {
            Cell? best = null;
            for (int row = around.Row - 1; row <= around.Row + 1; row++)
            {
                for (int column = around.Column - 1; column <= around.Column + 1; column++)
                {
                    var cell = new Cell(column, row);
                    if (!IsInside(cell) || !IsFree(cell))
                    {
                        continue;
                    }

                    if (best == null || Distance(cell, from) < Distance(best.Value, from))
                    {
                        best = cell;
                    }
                }
            }

            return best;
        }

        /// <summary>Two units trade cells.</summary>
        public void Swap(BattleUnit a, BattleUnit b)
        {
            Cell cellOfA = a.Cell;
            a.Cell = b.Cell;
            b.Cell = cellOfA;
            occupants[IndexOf(a.Cell)] = a;
            occupants[IndexOf(b.Cell)] = b;
        }

        public void Remove(BattleUnit unit)
        {
            occupants[IndexOf(unit.Cell)] = null;
        }

        public static int IndexOf(Cell cell)
        {
            return cell.Row * SimulationRules.COLUMNS + cell.Column;
        }

        public static Cell CellAt(int index)
        {
            return new Cell(index % SimulationRules.COLUMNS, index / SimulationRules.COLUMNS);
        }

        public static bool IsInside(Cell cell)
        {
            return cell.Column >= 0 && cell.Column < SimulationRules.COLUMNS
                   && cell.Row >= 0 && cell.Row < SimulationRules.ROWS;
        }

        public static bool IsInTeamHalf(Team team, Cell cell)
        {
            int firstRow = team == Team.TeamA ? 0 : SimulationRules.ROWS_PER_TEAM;
            return IsInside(cell) && cell.Row >= firstRow && cell.Row < firstRow + SimulationRules.ROWS_PER_TEAM;
        }

        /// <summary>Chebyshev distance: diagonal steps count as 1.</summary>
        public static int Distance(Cell a, Cell b)
        {
            return Math.Max(Math.Abs(a.Column - b.Column), Math.Abs(a.Row - b.Row));
        }

        /// <summary>How far a cell is along the viewer's forward direction: 0 at the viewer's back row, 5 at the far end.</summary>
        public static int ForwardRank(Team viewer, Cell cell)
        {
            return viewer == Team.TeamA ? cell.Row : SimulationRules.ROWS - 1 - cell.Row;
        }

        /// <summary>The neighbour of a cell at an index in the viewer's neighbour order; false if it is off the board.</summary>
        public static bool TryGetNeighbour(Team viewer, Cell cell, int index, out Cell neighbour)
        {
            int forward = viewer == Team.TeamA ? 1 : -1;
            neighbour = new Cell(cell.Column + NEIGHBOUR_COLUMN_STEPS[index], cell.Row + NEIGHBOUR_FORWARD_STEPS[index] * forward);
            return IsInside(neighbour);
        }
    }
}
