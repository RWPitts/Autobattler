using System;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One unit of a <see cref="BattleSetup"/>: which unit, its star level and the cell it starts on.</summary>
    [Serializable]
    public sealed class PlacementEntry
    {
        [SerializeField, Tooltip("The kind of unit placed here.")]
        private UnitAsset unit;

        [SerializeField, Range(1, SimulationRules.MAX_STAR_LEVEL), Tooltip("Star level: 1 to 3. Stars scale HP, attack damage and ability amounts.")]
        private int starLevel = 1;

        [SerializeField, Range(0, SimulationRules.COLUMNS - 1), Tooltip("Board column, 0 (left) to 6 (right).")]
        private int column;

        [SerializeField, Range(0, SimulationRules.ROWS - 1), Tooltip("Board row. Team A owns rows 0 to 2 (bottom), team B owns rows 3 to 5 (top).")]
        private int row;

        public UnitAsset Unit => unit;
        public int StarLevel => starLevel;
        public Cell Cell => new Cell(column, row);

        public UnitPlacement ToPlacement()
        {
            if (unit == null)
            {
                throw new InvalidOperationException("A placement has no unit.");
            }

            return new UnitPlacement(unit.ToDefinition(), starLevel, Cell);
        }
    }
}
