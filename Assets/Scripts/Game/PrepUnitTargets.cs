using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>The player's units on the prep screen as drag targets: a unit list row first, then a bench slot, then a board cell.</summary>
    public sealed class PrepUnitTargets : IUnitTargets
    {
        private readonly PartyContext party;
        private readonly UnitListView list;
        private readonly BenchView bench;
        private readonly BoardPicker board;
        private readonly DropCursor cursor;

        public PrepUnitTargets(PartyContext party, UnitListView list, BenchView bench, BoardPicker board, DropCursor cursor)
        {
            this.party = party;
            this.list = list;
            this.bench = bench;
            this.board = board;
            this.cursor = cursor;
        }

        public bool TryGetUnitAt(Vector2 panelPoint, out Slot slot, out Rect rect)
        {
            if (list.TryGetRow(panelPoint, out slot))
            {
                rect = list.RectOf(slot);
                return true;
            }

            if (bench.TryGetSlot(panelPoint, out slot))
            {
                rect = bench.RectOf(slot);
            }
            else if (board.TryGetOwnCell(panelPoint, out Cell cell))
            {
                slot = Slot.Board(cell);
                rect = board.PanelRectOf(cell);
            }
            else
            {
                rect = default;
                return false;
            }

            return party.State.Roster.Get(slot) != null;
        }

        public bool IsOverList(Vector2 panelPoint)
        {
            return list.Contains(panelPoint);
        }

        public void ShowDropTarget(Vector2 panelPoint, bool isAllowed)
        {
            if (list.TryGetRow(panelPoint, out Slot row))
            {
                list.ShowDropTarget(row, isAllowed);
            }
            else if (bench.TryGetSlot(panelPoint, out Slot benchSlot))
            {
                bench.ShowDropTarget(benchSlot, isAllowed);
            }
            else if (board.TryGetOwnCell(panelPoint, out Cell cell))
            {
                cursor.Show(cell, isAllowed);
            }
        }

        public void ClearDropTargets()
        {
            list.ShowDropTarget(null);
            bench.ShowDropTarget(null);
            cursor.Hide();
        }

        public void FollowDrag(Vector2? panelPoint)
        {
            list.FollowDrag(panelPoint);
        }
    }
}
