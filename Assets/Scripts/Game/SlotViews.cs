using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The one place that treats a bench slot and a board cell alike for the prep effects: where a slot is on the panel,
    /// and the small motions of the unit standing in it. The bench is UI; the board's units are drawn in the world.
    /// </summary>
    public sealed class SlotViews : IUnitViews
    {
        private readonly BoardPicker board;
        private readonly BenchView bench;
        private readonly PrepBoardView boardView;
        private readonly PlacementSettings settings;

        public SlotViews(BoardPicker board, BenchView bench, PrepBoardView boardView, PlacementSettings settings)
        {
            this.board = board;
            this.bench = bench;
            this.boardView = boardView;
            this.settings = settings;
        }

        /// <summary>Where a slot is on the panel.</summary>
        public Rect RectOf(Slot slot)
        {
            return slot.IsBench ? bench.RectOf(slot) : board.PanelRectOf(slot.Cell);
        }

        /// <summary>Hides or shows the unit in a slot, so an effect can bring it in later.</summary>
        public void SetHeld(Slot slot, bool isHeld)
        {
            if (slot.IsBench)
            {
                bench.SetHeld(slot, isHeld);
            }
            else
            {
                boardView.SetHeld(slot.Cell, isHeld);
            }
        }

        /// <summary>The unit in a slot grows from nothing, a little past its size, and settles.</summary>
        public void Pop(Slot slot)
        {
            if (slot.IsBench)
            {
                bench.PopIn(slot);
            }
            else
            {
                boardView.PopUnit(slot.Cell, settings.PopSeconds, settings.PopOvershoot);
            }
        }

        /// <summary>The unit in a slot squashes as if it had just landed.</summary>
        public void Squash(Slot slot)
        {
            if (slot.IsBench)
            {
                bench.Squash(slot);
            }
            else
            {
                boardView.SquashUnit(slot.Cell, settings.SquashSeconds, settings.SquashAmount);
            }
        }

        /// <summary>The gear pip at <paramref name="index"/> of the unit in a slot pops.</summary>
        public void PopGearPip(Slot slot, int index, float seconds, float overshoot)
        {
            if (slot.IsBench)
            {
                bench.PopGearPip(slot, index, seconds, overshoot);
            }
            else
            {
                boardView.PopGearPip(slot.Cell, index, seconds, overshoot);
            }
        }

        /// <summary>The unit's rank badge pops.</summary>
        public void PopRank(Slot slot, float seconds, float overshoot)
        {
            if (slot.IsBench)
            {
                bench.PopRank(slot, seconds, overshoot);
            }
            else
            {
                boardView.PopRank(slot.Cell, seconds, overshoot);
            }
        }
    }
}
