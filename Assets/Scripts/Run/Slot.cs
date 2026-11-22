using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Where a unit can sit: one of the 8 bench slots, or a cell of the player's half of the board.</summary>
    public readonly struct Slot : IEquatable<Slot>
    {
        private Slot(bool isBench, int benchIndex, Cell cell)
        {
            IsBench = isBench;
            BenchIndex = benchIndex;
            Cell = cell;
        }

        public static Slot Bench(int index)
        {
            return new Slot(true, index, default);
        }

        public static Slot Board(Cell cell)
        {
            return new Slot(false, 0, cell);
        }

        public bool IsBench { get; }

        /// <summary>The bench slot (0 to 7); only meaningful when <see cref="IsBench"/> is true.</summary>
        public int BenchIndex { get; }

        /// <summary>The board cell (columns 0-6, rows 0-2); only meaningful when <see cref="IsBench"/> is false.</summary>
        public Cell Cell { get; }

        public bool Equals(Slot other)
        {
            return IsBench == other.IsBench && (IsBench ? BenchIndex == other.BenchIndex : Cell == other.Cell);
        }

        public override bool Equals(object obj)
        {
            return obj is Slot other && Equals(other);
        }

        public override int GetHashCode()
        {
            return IsBench ? BenchIndex : -1 - Cell.GetHashCode();
        }

        public override string ToString()
        {
            return IsBench ? "bench " + BenchIndex : "board " + Cell;
        }
    }
}
