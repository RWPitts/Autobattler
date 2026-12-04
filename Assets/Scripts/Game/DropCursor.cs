using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The frame over a board cell that shows where a dragged unit or piece of gear would land: green when allowed, red when not.</summary>
    public sealed class DropCursor
    {
        private readonly BoardPicker board;
        private readonly PlacementSettings settings;
        private readonly VisualElement cursor;

        public DropCursor(VisualElement root, BoardPicker board, PlacementSettings settings)
        {
            this.board = board;
            this.settings = settings;
            cursor = root.Q("board-cursor");
        }

        public void Show(Cell cell, bool isAllowed)
        {
            cursor.style.borderTopColor = cursor.style.borderBottomColor = cursor.style.borderLeftColor = cursor.style.borderRightColor = settings.HighlightColor(isAllowed);
            cursor.style.backgroundColor = settings.HighlightFill(isAllowed);
            Rect rect = board.PanelRectOf(cell);
            cursor.style.left = rect.x;
            cursor.style.top = rect.y;
            cursor.style.width = rect.width;
            cursor.style.height = rect.height;
            cursor.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            cursor.style.display = DisplayStyle.None;
        }
    }
}
