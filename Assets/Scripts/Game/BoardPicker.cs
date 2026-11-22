using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Maps between the board's cells (drawn in the world) and points on the UI panel, so the screen can tell which of
    /// the player's cells a pointer is over and where to draw a marker on one.
    /// </summary>
    public sealed class BoardPicker
    {
        private readonly VisualElement root;
        private readonly Camera worldCamera;

        public BoardPicker(VisualElement root, Camera worldCamera)
        {
            this.root = root;
            this.worldCamera = worldCamera;
        }

        /// <summary>Finds the cell of the player's half (rows 0 to 2) under a panel point.</summary>
        public bool TryGetOwnCell(Vector2 panelPoint, out Cell cell)
        {
            Vector2 origin = PanelPositionOf(new Cell(0, 0));
            Vector2 columnStep = PanelPositionOf(new Cell(1, 0)) - origin;
            Vector2 rowStep = PanelPositionOf(new Cell(0, 1)) - origin;

            int column = Mathf.RoundToInt((panelPoint.x - origin.x) / columnStep.x);
            int row = Mathf.RoundToInt((panelPoint.y - origin.y) / rowStep.y);
            cell = new Cell(column, row);
            return column >= 0 && column < SimulationRules.COLUMNS && row >= 0 && row < SimulationRules.ROWS_PER_TEAM;
        }

        /// <summary>The rectangle a cell covers on the panel.</summary>
        public Rect PanelRectOf(Cell cell)
        {
            Vector3 center = BoardLayout.CellToWorld(cell);
            Vector2 centerOnPanel = PanelPosition(center);
            float halfWidth = Mathf.Abs(PanelPosition(center + Vector3.right * (BoardLayout.CELL_SIZE * 0.5f)).x - centerOnPanel.x);
            float halfHeight = Mathf.Abs(PanelPosition(center + Vector3.up * (BoardLayout.CELL_SIZE * 0.5f)).y - centerOnPanel.y);
            return new Rect(centerOnPanel.x - halfWidth, centerOnPanel.y - halfHeight, halfWidth * 2f, halfHeight * 2f);
        }

        private Vector2 PanelPositionOf(Cell cell)
        {
            return PanelPosition(BoardLayout.CellToWorld(cell));
        }

        private Vector2 PanelPosition(Vector3 world)
        {
            return RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, worldCamera);
        }
    }
}
