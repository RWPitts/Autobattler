using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>Where board cells sit in the world: 1 unit per cell, the board centred on the origin, team A's rows at the bottom.</summary>
    public static class BoardLayout
    {
        public const float CELL_SIZE = 1f;

        public static Vector3 CellToWorld(Cell cell)
        {
            float x = (cell.Column - (SimulationRules.COLUMNS - 1) / 2f) * CELL_SIZE;
            float y = (cell.Row - (SimulationRules.ROWS - 1) / 2f) * CELL_SIZE;
            return new Vector3(x, y, 0f);
        }
    }
}
