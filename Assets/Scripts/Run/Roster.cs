using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The units the player owns: 8 bench slots and the player's half of the board (rows 0-2, columns 0-6). Every unit
    /// is its own individual with a rank and XP; a copy of a unit already owned takes a bench slot like any other unit
    /// until the player trains a unit with it.
    /// </summary>
    public sealed class Roster
    {
        private readonly OwnedUnit[] bench = new OwnedUnit[RunRules.BENCH_SLOTS];
        private readonly OwnedUnit[,] board = new OwnedUnit[SimulationRules.ROWS_PER_TEAM, SimulationRules.COLUMNS];
        private readonly RunBonuses bonuses;

        /// <param name="bonuses">The run's leader and boons, which every unit the roster takes follows (promotion pick levels, training XP).</param>
        internal Roster(RunBonuses bonuses)
        {
            this.bonuses = bonuses;
        }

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

        /// <summary>Whether the player owns a unit of this one's class (any kind), on the bench or the board: one it could train.</summary>
        public bool OwnsClassMate(CatalogEntry entry)
        {
            foreach ((Slot _, OwnedUnit unit) in Occupied())
            {
                if (unit.Entry.Class == entry.Class)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The first unit with a promotion pick open (bench in slot order, then the board row by row), or null when none has.</summary>
        public Slot? FirstPromotable()
        {
            foreach ((Slot slot, OwnedUnit unit) in Occupied())
            {
                if (unit.CanPromote)
                {
                    return slot;
                }
            }

            return null;
        }

        /// <summary>Whether the player owns no unit at all, on the bench or the board.</summary>
        public bool IsEmpty => Occupied().Count == 0;

        /// <summary>Whether there is a free bench slot.</summary>
        public bool HasFreeBenchSlot => FirstFreeBenchSlot() >= 0;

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

        /// <summary>Takes a new unit into the first free bench slot and returns it; check <see cref="HasFreeBenchSlot"/> first.</summary>
        internal Slot Add(OwnedUnit unit)
        {
            int free = FirstFreeBenchSlot();
            if (free < 0)
            {
                throw new InvalidOperationException("The bench is full; check HasFreeBenchSlot first.");
            }

            Write(Slot.Bench(free), unit);
            return Slot.Bench(free);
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
            unit?.FollowBonuses(bonuses);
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

        /// <summary>
        /// Trains the unit in <paramref name="target"/> with the copy in <paramref name="copy"/> (any unit of the same
        /// class in another slot): the target gains the training XP (raised by the copy's bonus levels) plus the XP the copy earned in fights, and the copy is
        /// used up. The target keeps its own promotion branch; one of the same kind with none takes the copy's. It keeps the
        /// higher gear slot count of the two (the copy's gear is the prep state's to put away).
        /// </summary>
        internal PrepResult Train(Slot copy, Slot target, out TrainInfo info)
        {
            PrepResult check = CheckTrain(copy, target, out info);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            OwnedUnit trained = Get(target);
            OwnedUnit source = Get(copy);
            trained.TakePicks(PicksAfterTraining(source, trained, info.RankAfter));
            trained.KeepMoreSlots(source.Slots);

            trained.AddXp(info.XpGained);
            Write(copy, null);
            return PrepResult.Ok;
        }

        /// <summary>Whether <see cref="Train"/> would work, and the reason when it would not; when it would, <paramref name="info"/> says what it would do. Changes nothing.</summary>
        internal PrepResult CheckTrain(Slot copy, Slot target, out TrainInfo info)
        {
            info = default;
            PrepResult check = Validate(copy);
            if (check == PrepResult.Ok)
            {
                check = Validate(target);
            }

            if (check != PrepResult.Ok)
            {
                return check;
            }

            OwnedUnit source = Get(copy);
            OwnedUnit trained = Get(target);
            if (source == null || trained == null)
            {
                return PrepResult.EmptySlot;
            }

            if (copy.Equals(target) || source.Entry.Class != trained.Entry.Class)
            {
                return PrepResult.NotSameUnit;
            }

            if (trained.Rank >= SimulationRules.MAX_RANK)
            {
                return PrepResult.MaxRank;
            }

            int gained = RunRules.CopyTrainingXp(bonuses.TrainXp, source.BonusLevels, RunRules.CURRENT_ACT) + source.EarnedXp;
            (int rankAfter, _) = UnitXp.Advance(trained.Rank, trained.Xp, gained);
            bool unlocksPick = UnlocksPick(PicksAfterTraining(source, trained, rankAfter), trained, rankAfter);
            info = new TrainInfo(trained.Entry, copy, target, gained, trained.Rank, rankAfter, unlocksPick, source.BonusLevels);
            return PrepResult.Ok;
        }

        /// <summary>Gives the unit in <paramref name="target"/> the XP of a Training die face (<see cref="CheckFaceTraining"/> must allow it).</summary>
        internal void TrainWithFace(Slot target, int xp)
        {
            Get(target).AddXp(xp);
        }

        /// <summary>
        /// Whether a Training die face giving <paramref name="xp"/> could train the unit in <paramref name="target"/>: any
        /// unit the player owns, board or bench, below the top rank. When it could, <paramref name="info"/> says what it
        /// would do. Changes nothing.
        /// </summary>
        internal PrepResult CheckFaceTraining(Slot target, int xp, out TrainInfo info)
        {
            info = default;
            if (IsEmpty)
            {
                return PrepResult.NoUnitToTrain;
            }

            PrepResult check = Validate(target);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            OwnedUnit trained = Get(target);
            if (trained == null)
            {
                return PrepResult.EmptySlot;
            }

            if (trained.Rank >= SimulationRules.MAX_RANK)
            {
                return PrepResult.MaxRank;
            }

            (int rankAfter, _) = UnitXp.Advance(trained.Rank, trained.Xp, xp);
            info = TrainInfo.FromFace(trained.Entry, target, xp, trained.Rank, rankAfter, UnlocksPick(trained.Picks, trained, rankAfter));
            return PrepResult.Ok;
        }

        /// <summary>Whether the trained unit crosses the level of a promotion pick it will have open once it reaches <paramref name="rankAfter"/>.</summary>
        private bool UnlocksPick(UnitPicks picksAfter, OwnedUnit trained, int rankAfter)
        {
            PromotionPick nextPick = picksAfter.NextPick(trained.Entry.Options, rankAfter, bonuses.PickLevel);
            return nextPick != PromotionPick.None && trained.Rank < bonuses.PickLevel(nextPick);
        }

        /// <summary>
        /// The trained unit keeps its own picks; one with no branch takes the copy's picks up to the level it reaches, but
        /// only from a unit of the same kind (a branch reshapes that kind's own move).
        /// </summary>
        private UnitPicks PicksAfterTraining(OwnedUnit source, OwnedUnit trained, int rankAfter)
        {
            if (trained.Branch != PickOption.None || source.Entry.Id != trained.Entry.Id)
            {
                return trained.Picks;
            }

            return source.Picks.UpTo(rankAfter, bonuses.PickLevel);
        }
    }
}
