using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// A board cell. Columns are the 7 lanes, 0-6 from top to bottom on screen; rows run 0-5 from team A's back row (left) to team B's back row (right).
    /// </summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public Cell(int column, int row)
        {
            Column = column;
            Row = row;
        }

        public int Column { get; }
        public int Row { get; }

        public bool Equals(Cell other)
        {
            return Column == other.Column && Row == other.Row;
        }

        public override bool Equals(object obj)
        {
            return obj is Cell other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Row * SimulationRules.COLUMNS + Column;
        }

        public static bool operator ==(Cell a, Cell b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(Cell a, Cell b)
        {
            return !a.Equals(b);
        }

        public override string ToString()
        {
            return "(" + Column + "," + Row + ")";
        }
    }
}
