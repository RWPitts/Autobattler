using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>One unit placed on the board before the fight.</summary>
    public readonly struct UnitPlacement
    {
        private static readonly GearPiece[] NO_GEAR = new GearPiece[0];

        /// <param name="gear">The gear the unit fights with, at most <see cref="SimulationRules.MAX_GEAR_PIECES"/> pieces; null for none.</param>
        public UnitPlacement(UnitDefinition definition, int rank, Cell cell, IReadOnlyList<GearPiece> gear = null)
            : this(definition, rank, cell, gear, false)
        {
        }

        private UnitPlacement(UnitDefinition definition, int rank, Cell cell, IReadOnlyList<GearPiece> gear, bool startsAtHalfHp)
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

            Definition = definition;
            Rank = rank;
            Cell = cell;
            Gear = gear ?? NO_GEAR;
            StartsAtHalfHp = startsAtHalfHp;
        }

        public UnitDefinition Definition { get; }
        public int Rank { get; }
        public Cell Cell { get; }
        public IReadOnlyList<GearPiece> Gear { get; }

        /// <summary>Tests only: the unit starts the fight at half its max HP (rounded down, at least 1). The game always places units at full HP.</summary>
        internal bool StartsAtHalfHp { get; }

        /// <summary>Tests only: the same placement starting at half HP, so heals and below-half rules have something to act on from the first tick.</summary>
        internal UnitPlacement StartingAtHalfHp()
        {
            return new UnitPlacement(Definition, Rank, Cell, Gear, true);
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
