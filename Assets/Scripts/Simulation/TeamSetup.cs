using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>One unit placed on the board before the fight.</summary>
    public readonly struct UnitPlacement
    {
        private static readonly GearPiece[] NO_GEAR = new GearPiece[0];

        /// <param name="gear">The gear the unit fights with, at most <see cref="SimulationRules.MAX_GEAR_PIECES"/> pieces; null for none.</param>
        /// <param name="capstone">The level-20 capstone it picked; None for none.</param>
        /// <param name="capstoneUnit">The unit its capstone grows when its own move grows none (Wild Growth's treant); null for none.</param>
        /// <param name="isBoss">A boss: a Dominate holds it for less time.</param>
        /// <param name="secondCapstone">A Legend's other class capstone; None for none.</param>
        /// <param name="ascendedClass">The other class whose rule an ascended unit also has (see <see cref="ClassIds"/>).</param>
        public UnitPlacement(UnitDefinition definition, int rank, Cell cell, IReadOnlyList<GearPiece> gear = null, ClassCapstone capstone = ClassCapstone.None,
            UnitDefinition capstoneUnit = null, bool isBoss = false, ClassCapstone secondCapstone = ClassCapstone.None, int ascendedClass = UnitDefinition.NO_CLASS)
            : this(definition, rank, cell, gear, capstone, capstoneUnit, isBoss, secondCapstone, ascendedClass, false)
        {
        }

        private UnitPlacement(UnitDefinition definition, int rank, Cell cell, IReadOnlyList<GearPiece> gear, ClassCapstone capstone, UnitDefinition capstoneUnit,
            bool isBoss, ClassCapstone secondCapstone, int ascendedClass, bool startsAtHalfHp)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (rank < 1 || rank > SimulationRules.MAX_RANK)
            {
                throw new ArgumentOutOfRangeException(nameof(rank));
            }

            if (gear != null && gear.Count > SimulationRules.MAX_GEAR_PIECES)
            {
                throw new ArgumentOutOfRangeException(nameof(gear));
            }

            if (ascendedClass < UnitDefinition.NO_CLASS || ascendedClass >= SimulationRules.MAX_CLASSES)
            {
                throw new ArgumentOutOfRangeException(nameof(ascendedClass));
            }

            Definition = definition;
            Rank = rank;
            Cell = cell;
            Gear = gear ?? NO_GEAR;
            Capstone = capstone;
            CapstoneUnit = capstoneUnit;
            IsBoss = isBoss;
            SecondCapstone = secondCapstone;
            AscendedClass = ascendedClass;
            StartsAtHalfHp = startsAtHalfHp;
        }

        public UnitDefinition Definition { get; }
        public int Rank { get; }
        public Cell Cell { get; }
        public IReadOnlyList<GearPiece> Gear { get; }
        public ClassCapstone Capstone { get; }
        public UnitDefinition CapstoneUnit { get; }

        public ClassCapstone SecondCapstone { get; }

        /// <summary>The other class whose rule it also has; <see cref="UnitDefinition.NO_CLASS"/> for none.</summary>
        public int AscendedClass { get; }

        /// <summary>A boss: a Dominate holds it for <see cref="SimulationRules.DOMINATE_BOSS_TICKS"/> instead of the usual time.</summary>
        public bool IsBoss { get; }

        /// <summary>Tests only: the unit starts the fight at half its max HP (rounded down, at least 1). The game always places units at full HP.</summary>
        internal bool StartsAtHalfHp { get; }

        /// <summary>Tests only: the same placement starting at half HP, so heals and below-half rules have something to act on from the first tick.</summary>
        internal UnitPlacement StartingAtHalfHp()
        {
            return new UnitPlacement(Definition, Rank, Cell, Gear, Capstone, CapstoneUnit, IsBoss, SecondCapstone, AscendedClass, true);
        }
    }

    /// <summary>
    /// A team's placements, all in that team's own half. In a fight, unit ids run through team A's placements in
    /// order (0 to count - 1) and then team B's.
    /// </summary>
    public sealed class TeamSetup
    {
        private readonly UnitPlacement[] placements;

        public TeamSetup(IEnumerable<UnitPlacement> placements)
        {
            this.placements = new List<UnitPlacement>(placements).ToArray();
        }

        public IReadOnlyList<UnitPlacement> Placements => placements;
    }
}
