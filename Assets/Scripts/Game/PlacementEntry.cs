using System;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One unit of a <see cref="BattleSetup"/>: which unit, its rank and the cell it starts on. Enemy groups also say which floor of their stage the unit joins on and how fast its rank rises.</summary>
    [Serializable]
    public sealed class PlacementEntry
    {
        [SerializeField, Tooltip("The kind of unit placed here.")]
        private UnitAsset unit;

        [SerializeField, Range(1, SimulationRules.MAX_RANK), Tooltip("Rank: 1 to 9. Each rank adds 25% of the unit's rank 1 HP, attack damage and ability amounts. For an enemy group, the rank on the floor the unit joins.")]
        private int rank = 1;

        [SerializeField, Min(0), Tooltip("Enemy groups only: the rank rises every this many floors into the group's stage (0 = it never rises). Ignored by the test battle and the practice loop.")]
        private int riseEvery;

        [SerializeField, Min(1), Tooltip("Enemy groups only: how many ranks it gains each time it rises. Ignored by the test battle and the practice loop.")]
        private int riseStep = 1;

        [SerializeField, Min(0), Tooltip("Enemy groups only: the unit joins this many floors after the first floor of the group's stage (0 = it is there from the start). Ignored by the test battle and the practice loop.")]
        private int joinOffset;

        [SerializeField, Range(0, SimulationRules.COLUMNS - 1), Tooltip("Board lane, 0 (top) to 6 (bottom).")]
        private int column;

        [SerializeField, Range(0, SimulationRules.ROWS - 1), Tooltip("Board row. Team A owns rows 0 to 2 (left), team B owns rows 3 to 5 (right).")]
        private int row;

        public UnitAsset Unit => unit;
        public int Rank => rank;
        public int RiseEvery => riseEvery;
        public int RiseStep => riseStep;
        public int JoinOffset => joinOffset;
        public Cell Cell => new Cell(column, row);

        /// <summary>A copy of this entry with the rank it has on a floor and no further rise, for showing an enemy group on a floor.</summary>
        public PlacementEntry AtFloor(int floor, int firstFloor)
        {
            var copy = (PlacementEntry)MemberwiseClone();
            copy.rank = EnemyPlacement.RankOnFloor(rank, riseEvery, riseStep, floor, firstFloor + joinOffset);
            copy.riseEvery = 0;
            return copy;
        }

        /// <summary>True when the unit has joined by this floor of a stage that starts on <paramref name="firstFloor"/>.</summary>
        public bool IsPresentOn(int floor, int firstFloor)
        {
            return EnemyPlacement.IsPresentOn(joinOffset, floor, firstFloor);
        }

        public UnitPlacement ToPlacement()
        {
            if (unit == null)
            {
                throw new InvalidOperationException("A placement has no unit.");
            }

            return new UnitPlacement(unit.ToDefinition(), rank, Cell);
        }
    }
}
