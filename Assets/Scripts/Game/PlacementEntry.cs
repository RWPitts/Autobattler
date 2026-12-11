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

        [SerializeField, Range(1, SimulationRules.MAX_RANK), Tooltip("Rank (the unit's level): 1 to 27. Each one adds 10% of the unit's level 1 HP, attack damage and ability amounts. For an enemy group, the level on the floor the unit joins, never above the Act's expected level + 2.")]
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

        [SerializeField, Tooltip("Test battles only: the level-20 capstone the unit fights with, its class's first or second (None for none). Enemy groups and the practice loop ignore it.")]
        private PickOption capstone;

        public UnitAsset Unit => unit;
        public int Rank => rank;
        public int RiseEvery => riseEvery;
        public int RiseStep => riseStep;
        public int JoinOffset => joinOffset;
        public Cell Cell => new Cell(column, row);
        public PickOption Capstone => capstone;

        /// <summary>A copy of this entry with the rank it has on a floor (never above <see cref="RunRules.EnemyLevelCap"/>) and no further rise, for showing an enemy group on a floor.</summary>
        public PlacementEntry AtFloor(int floor, int firstFloor)
        {
            var copy = (PlacementEntry)MemberwiseClone();
            int authored = EnemyPlacement.RankOnFloor(rank, riseEvery, riseStep, floor, firstFloor + joinOffset);
            copy.rank = Math.Min(authored, RunRules.EnemyLevelCap(floor));
            copy.riseEvery = 0;
            return copy;
        }

        /// <summary>True when the unit has joined by this floor of a stage that starts on <paramref name="firstFloor"/>.</summary>
        public bool IsPresentOn(int floor, int firstFloor)
        {
            return EnemyPlacement.IsPresentOn(joinOffset, floor, firstFloor);
        }

        /// <summary>The unit placed for the simulation. With <paramref name="capstones"/> (test battles), it also fights with its <see cref="Capstone"/>.</summary>
        public UnitPlacement ToPlacement(CapstoneCatalogAsset capstones = null)
        {
            if (unit == null)
            {
                throw new InvalidOperationException("A placement has no unit.");
            }

            CapstoneCatalogAsset.Capstone picked = capstones != null && capstone != PickOption.None ? capstones.Get(unit.UnitClass, capstone) : null;
            if (picked == null)
            {
                return new UnitPlacement(unit.ToDefinition(), rank, Cell);
            }

            CapstoneRule rule = picked.Rule;
            return new UnitPlacement(unit.ToDefinition(), rank, Cell, capstone: rule.Kind, capstoneUnit: rule.GrownUnit);
        }
    }
}
