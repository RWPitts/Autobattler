using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The units the player owns: 8 bench slots and the player's half of the board (rows 0-2, columns 0-6). Three
    /// units with the same catalog id and star level, board and bench together, merge into one a star higher as soon
    /// as the third arrives; merges cascade up to 3 stars (a 3-star unit never merges).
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

        /// <summary>Whether there is a free bench slot.</summary>
        public bool HasFreeBenchSlot => FirstFreeBenchSlot() >= 0;

        /// <summary>Whether a new unit of this star level can be taken in: a free bench slot, or it completes a merge (no slot needed).</summary>
        public bool CanAdd(CatalogEntry entry, int starLevel = 1)
        {
            bool completesMerge = starLevel < SimulationRules.MAX_STAR_LEVEL
                && OwnedCopies(entry, starLevel).Count == RunRules.MERGE_COPIES - 1;
            return HasFreeBenchSlot || completesMerge;
        }

        /// <summary>
        /// The star level a newly gained copy of this unit (1 star unless said) would end up as: one more when it
        /// completes a merge, one more again when that merge completes another (up to 3 stars), or 0 when it merges
        /// with nothing. It follows the same steps as <see cref="Add"/> and changes nothing.
        /// </summary>
        public int MergeStarIfAdded(CatalogEntry entry, int starLevel = 1)
        {
            int star = starLevel;
            while (star < SimulationRules.MAX_STAR_LEVEL && OwnedCopies(entry, star).Count >= RunRules.MERGE_COPIES - 1)
            {
                star++;
            }

            return star == starLevel ? 0 : star;
        }

        /// <summary>Every unit owned with the slot it stands in: the bench in slot order, then the board row by row.</summary>
        internal List<(Slot Slot, OwnedUnit Unit)> Occupied()
        {
            var units = new List<(Slot, OwnedUnit)>();
            for (int i = 0; i < bench.Length; i++)
            {
                if (bench[i] != null)
                {
                    units.Add((Slot.Bench(i), bench[i]));
                }
            }

            for (int row = 0; row < board.GetLength(0); row++)
            {
                for (int column = 0; column < board.GetLength(1); column++)
                {
                    if (board[row, column] != null)
                    {
                        units.Add((Slot.Board(new Cell(column, row)), board[row, column]));
                    }
                }
            }

            return units;
        }

        /// <summary>Puts a unit straight into a slot (for loading a save); the slot must be valid and empty.</summary>
        internal void Place(Slot slot, OwnedUnit unit)
        {
            Write(slot, unit);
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
        internal AddOutcome Add(OwnedUnit unit)
        {
            var merges = new List<MergeInfo>();
            List<OwnedUnit> copies = OwnedCopies(unit.Entry, unit.StarLevel);
            copies.Add(unit);
            if (unit.StarLevel >= SimulationRules.MAX_STAR_LEVEL || copies.Count < RunRules.MERGE_COPIES)
            {
                int free = FirstFreeBenchSlot();
                if (free < 0)
                {
                    throw new InvalidOperationException("The bench is full; check CanAdd first.");
                }

                bench[free] = unit;
                return new AddOutcome(Slot.Bench(free), merges);
            }

            OwnedUnit merged = Merge(copies, merges);
            while (merged.StarLevel < SimulationRules.MAX_STAR_LEVEL)
            {
                copies = OwnedCopies(merged.Entry, merged.StarLevel);
                if (copies.Count < RunRules.MERGE_COPIES)
                {
                    break;
                }

                merged = Merge(copies, merges);
            }

            return new AddOutcome(null, merges);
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
            PrepResult check = CheckMove(from, to, boardSize);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            OwnedUnit moving = Get(from);
            OwnedUnit displaced = Get(to);
            Write(to, moving);
            Write(from, displaced);
            return PrepResult.Ok;
        }

        /// <summary>Whether <see cref="Move"/> would work, and the reason when it would not. Changes nothing.</summary>
        internal PrepResult CheckMove(Slot from, Slot to, int boardSize)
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

            if (Get(from) == null)
            {
                return PrepResult.EmptySlot;
            }

            bool takesEmptyBoardCell = Get(to) == null && from.IsBench && !to.IsBench;
            return takesEmptyBoardCell && BoardCount >= boardSize ? PrepResult.BoardFull : PrepResult.Ok;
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
        private OwnedUnit Merge(List<OwnedUnit> copies, List<MergeInfo> merges)
        {
            Slot target = MergeTarget(copies);
            int goldSpent = 0;
            var sources = new List<Slot>();
            bool includesBoughtCard = false;
            foreach (OwnedUnit copy in copies)
            {
                goldSpent += copy.GoldSpent;
                if (TryFindSlot(copy, out Slot slot))
                {
                    sources.Add(slot);
                    Write(slot, null);
                }
                else
                {
                    includesBoughtCard = true;
                }
            }

            OwnedUnit earliest = copies[0];
            var merged = new OwnedUnit(earliest.Entry, earliest.StarLevel + 1, goldSpent, earliest.AcquiredOrder);
            Write(target, merged);
            merges.Add(new MergeInfo(merged.Entry, merged.StarLevel, target, sources, includesBoughtCard));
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
