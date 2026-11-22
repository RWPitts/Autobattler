using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>One enemy unit of a group: its catalog id, star level and cell (columns 0-6, rows 3-5, the enemy half).</summary>
    public readonly struct EnemyPlacement
    {
        public EnemyPlacement(string unitId, int starLevel, Cell cell)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                throw new ArgumentException("An enemy needs a unit id.", nameof(unitId));
            }

            if (starLevel < 1 || starLevel > SimulationRules.MAX_STAR_LEVEL)
            {
                throw new ArgumentOutOfRangeException(nameof(starLevel));
            }

            bool inEnemyHalf = cell.Column >= 0 && cell.Column < SimulationRules.COLUMNS
                && cell.Row >= SimulationRules.ROWS_PER_TEAM && cell.Row < SimulationRules.ROWS;
            if (!inEnemyHalf)
            {
                throw new ArgumentOutOfRangeException(nameof(cell), "Enemies stand in rows 3 to 5.");
            }

            UnitId = unitId;
            StarLevel = starLevel;
            Cell = cell;
        }

        public string UnitId { get; }
        public int StarLevel { get; }
        public Cell Cell { get; }
    }
}
