using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Tells the <see cref="BoardFocus"/> which unit the pointer is over during prep: a unit of the player's board or
    /// one of the next enemy team's. Pointing at anything else (empty cells, the shop, the bench, a button) is no unit.
    /// </summary>
    public sealed class BoardHover
    {
        private readonly VisualElement root;
        private readonly PracticeLoop loop;
        private readonly BoardPicker board;
        private readonly BoardFocus focus;

        public BoardHover(VisualElement root, PracticeLoop loop, BoardPicker board, BoardFocus focus)
        {
            this.root = root;
            this.loop = loop;
            this.board = board;
            this.focus = focus;
            root.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerLeaveEvent>(evt => focus.SetHovered(null));
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            bool isOverBareBoard = evt.target == root && loop.Phase == PracticePhase.Prep && !focus.IsDragging;
            if (isOverBareBoard && board.TryGetCell(evt.position, out Cell cell) && HasUnitAt(cell))
            {
                focus.SetHovered(cell);
            }
            else
            {
                focus.SetHovered(null);
            }
        }

        private bool HasUnitAt(Cell cell)
        {
            if (cell.Row < SimulationRules.ROWS_PER_TEAM)
            {
                return loop.State.Roster.Get(Slot.Board(cell)) != null;
            }

            foreach (PlacementEntry placement in loop.Enemy.Placements)
            {
                if (placement.Cell == cell)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
