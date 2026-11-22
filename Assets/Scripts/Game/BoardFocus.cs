using System;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// What the player is pointing at on the prep board right now: the unit under the pointer, the unit being dragged
    /// and the cell it is held over, and whether the "Show targets" toggle is on. The controls write it and the
    /// previews (target lines, counter glow) read it, so none of them need to know about the others.
    /// </summary>
    public sealed class BoardFocus
    {
        /// <summary>Raised whenever one of the values below changes.</summary>
        public event Action OnChanged;

        /// <summary>The cell of the unit (the player's or the enemy's) under the pointer, or null. Always null while dragging.</summary>
        public Cell? HoveredCell { get; private set; }

        public bool IsDragging { get; private set; }

        /// <summary>The slot the dragged unit came from. Only meaningful while <see cref="IsDragging"/>.</summary>
        public Slot DragSource { get; private set; }

        /// <summary>The cell of the player's half the dragged unit is held over, or null when it is held over anything else.</summary>
        public Cell? DragCell { get; private set; }

        /// <summary>Whether every unit's first-target line is drawn (the "Show targets" toggle).</summary>
        public bool ShowAllTargets { get; private set; }

        public void SetHovered(Cell? cell)
        {
            if (Nullable.Equals(HoveredCell, cell))
            {
                return;
            }

            HoveredCell = cell;
            OnChanged?.Invoke();
        }

        public void BeginDrag(Slot source)
        {
            IsDragging = true;
            DragSource = source;
            DragCell = null;
            HoveredCell = null;
            OnChanged?.Invoke();
        }

        public void SetDragCell(Cell? cell)
        {
            if (!IsDragging || Nullable.Equals(DragCell, cell))
            {
                return;
            }

            DragCell = cell;
            OnChanged?.Invoke();
        }

        public void EndDrag()
        {
            if (!IsDragging)
            {
                return;
            }

            IsDragging = false;
            DragCell = null;
            OnChanged?.Invoke();
        }

        public void SetShowAllTargets(bool show)
        {
            if (ShowAllTargets == show)
            {
                return;
            }

            ShowAllTargets = show;
            OnChanged?.Invoke();
        }
    }
}
