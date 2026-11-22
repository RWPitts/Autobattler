using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The units the player owns: 8 bench slots and the player's half of the board (rows 0-2, columns 0-6). Three
    /// units with the same catalog id and star level, board and bench together, merge into one a star higher as soon
    /// as the third arrives; merges cascade up to 3 stars.
    /// </summary>
    public sealed class Roster
    {
        private readonly OwnedUnit[] bench = new OwnedUnit[RunRules.BENCH_SLOTS];
        private readonly OwnedUnit[,] board = new OwnedUnit[SimulationRules.ROWS_PER_TEAM, SimulationRules.COLUMNS];

        /// <summary>How many units stand on the board.</summary>
        public int BoardCount
        {
            get
            {
                int count = 0;
                foreach (OwnedUnit unit in board)
                {
                    if (unit != null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>The unit in a slot, or null when the slot is empty or does not exist.</summary>
        public OwnedUnit Get(Slot slot)
        {
            if (Validate(slot) != PrepResult.Ok)
            {
                return null;
            }

            return slot.IsBench ? bench[slot.BenchIndex] : board[slot.Cell.Row, slot.Cell.Column];
        }

        /// <summary>Whether a bought unit can be taken in: a free bench slot, or it completes a merge (no slot needed).</summary>
        public bool CanAdd(CatalogEntry entry)
        {
            return FirstFreeBenchSlot() >= 0 || OwnedCopies(entry, 1).Count == RunRules.MERGE_COPIES - 1;
        }

        internal static PrepResult Validate(Slot slot)
        {
            if (slot.IsBench)
            {
                bool onBench = slot.BenchIndex >= 0 && slot.BenchIndex < RunRules.BENCH_SLOTS;
                return onBench ? PrepResult.Ok : PrepResult.InvalidBenchSlot;
            }

            Cell cell = slot.Cell;
            bool onBoard = cell.Column >= 0 && cell.Column < SimulationRules.COLUMNS
                && cell.Row >= 0 && cell.Row < SimulationRules.ROWS_PER_TEAM;
            return onBoard ? PrepResult.Ok : PrepResult.InvalidCell;
        }

        /// <summary>Takes in a newly bought unit: it merges at once if it is the third copy, else takes the first free bench slot.</summary>
        internal void Add(OwnedUnit unit)
        {
            List<OwnedUnit> copies = OwnedCopies(unit.Entry, unit.StarLevel);
            copies.Add(unit);
            if (copies.Count < RunRules.MERGE_COPIES)
            {
                int free = FirstFreeBenchSlot();
                if (free < 0)
                {
                    throw new InvalidOperationException("The bench is full; check CanAdd first.");
                }

                bench[free] = unit;
                return;
            }

            OwnedUnit merged = Merge(copies);
            while (merged.StarLevel < SimulationRules.MAX_STAR_LEVEL)
            {
                copies = OwnedCopies(merged.Entry, merged.StarLevel);
                if (copies.Count < RunRules.MERGE_COPIES)
                {
                    break;
                }

                merged = Merge(copies);
            }
        }

        internal void Remove(Slot slot)
        {
            Write(slot, null);
        }

        /// <summary>
        /// Moves a unit to a slot; a unit already there swaps places with it. A bench unit cannot take an empty board
        /// cell when the board already holds <paramref name="boardSize"/> units.
        /// </summary>
        internal PrepResult Move(Slot from, Slot to, int boardSize)
        {
            PrepResult check = Validate(from);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            check = Validate(to);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            OwnedUnit moving = Get(from);
            if (moving == null)
            {
                return PrepResult.EmptySlot;
            }

            OwnedUnit displaced = Get(to);
            if (displaced == null && from.IsBench && !to.IsBench && BoardCount >= boardSize)
            {
                return PrepResult.BoardFull;
            }

            Write(to, moving);
            Write(from, displaced);
            return PrepResult.Ok;
        }

        private void Write(Slot slot, OwnedUnit unit)
        {
            if (slot.IsBench)
            {
                bench[slot.BenchIndex] = unit;
            }
            else
            {
                board[slot.Cell.Row, slot.Cell.Column] = unit;
            }
        }

        private int FirstFreeBenchSlot()
        {
            for (int i = 0; i < bench.Length; i++)
            {
                if (bench[i] == null)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The units on the bench and board with this catalog id and star level, earliest acquired first.</summary>
        private List<OwnedUnit> OwnedCopies(CatalogEntry entry, int starLevel)
        {
            var copies = new List<OwnedUnit>();
            foreach (OwnedUnit unit in bench)
            {
                AddIfCopy(copies, unit, entry, starLevel);
            }

            foreach (OwnedUnit unit in board)
            {
                AddIfCopy(copies, unit, entry, starLevel);
            }

            copies.Sort((a, b) => a.AcquiredOrder.CompareTo(b.AcquiredOrder));
            return copies;
        }

        private static void AddIfCopy(List<OwnedUnit> copies, OwnedUnit unit, CatalogEntry entry, int starLevel)
        {
            if (unit != null && unit.Entry.Id == entry.Id && unit.StarLevel == starLevel)
            {
                copies.Add(unit);
            }
        }

        /// <summary>
        /// Combines copies (earliest acquired first; the last one may be a unit just bought that has no slot yet) into
        /// one unit a star higher. It takes the board spot of the earliest copy on the board, or else the bench slot of
        /// the earliest copy, and keeps all the gold spent.
        /// </summary>
        private OwnedUnit Merge(List<OwnedUnit> copies)
        {
            Slot target = MergeTarget(copies);
            int goldSpent = 0;
            foreach (OwnedUnit copy in copies)
            {
                goldSpent += copy.GoldSpent;
                if (TryFindSlot(copy, out Slot slot))
                {
                    Write(slot, null);
                }
            }

            OwnedUnit earliest = copies[0];
            var merged = new OwnedUnit(earliest.Entry, earliest.StarLevel + 1, goldSpent, earliest.AcquiredOrder);
            Write(target, merged);
            return merged;
        }

        private Slot MergeTarget(List<OwnedUnit> copies)
        {
            Slot? firstOnBench = null;
            foreach (OwnedUnit copy in copies)
            {
                if (!TryFindSlot(copy, out Slot slot))
                {
                    continue;
                }

                if (!slot.IsBench)
                {
                    return slot;
                }

                firstOnBench ??= slot;
            }

            return firstOnBench.Value;
        }

        private bool TryFindSlot(OwnedUnit unit, out Slot slot)
        {
            for (int i = 0; i < bench.Length; i++)
            {
                if (bench[i] == unit)
                {
                    slot = Slot.Bench(i);
                    return true;
                }
            }

            for (int row = 0; row < board.GetLength(0); row++)
            {
                for (int column = 0; column < board.GetLength(1); column++)
                {
                    if (board[row, column] == unit)
                    {
                        slot = Slot.Board(new Cell(column, row));
                        return true;
                    }
                }
            }

            slot = default;
            return false;
        }
    }
}
