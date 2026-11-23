using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>Where board cells sit in the world: a side view with team A's rows on the left, lane 0 at the top, centred on the origin.</summary>
    public static class BoardLayout
    {
        /// <summary>World width of a cell: one row of depth, running left to right.</summary>
        public const float CELL_WIDTH = 1f;

        /// <summary>World height of a cell: one lane, stacked top to bottom (less than a unit, so lanes overlap a little).</summary>
        public const float CELL_HEIGHT = 0.75f;

        /// <summary>The drawn size of a unit, in world units.</summary>
        public const float UNIT_SIZE = 1f;

        public static Vector3 CellToWorld(Cell cell)
        {
            return CellSpaceToWorld(new Vector2(cell.Column, cell.Row));
        }

        /// <summary>The world position of a point in cell space, where x is a fractional column and y a fractional row.</summary>
        public static Vector3 CellSpaceToWorld(Vector2 cellSpace)
        {
            float x = (cellSpace.y - (SimulationRules.ROWS - 1) / 2f) * CELL_WIDTH;
            float y = ((SimulationRules.COLUMNS - 1) / 2f - cellSpace.x) * CELL_HEIGHT;
            return new Vector3(x, y, 0f);
        }
    }
}
