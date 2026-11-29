using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>One unit placed on the board before the fight.</summary>
    public readonly struct UnitPlacement
    {
        private static readonly GearPiece[] NO_GEAR = new GearPiece[0];

        /// <param name="isWounded">A Wounded unit starts the fight at half its max HP (<see cref="SimulationRules.WoundedStartHp"/>).</param>
        /// <param name="gear">The gear the unit fights with, at most <see cref="SimulationRules.MAX_GEAR_PIECES"/> pieces; null for none.</param>
        public UnitPlacement(UnitDefinition definition, int rank, Cell cell, bool isWounded = false, IReadOnlyList<GearPiece> gear = null)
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
            IsWounded = isWounded;
            Gear = gear ?? NO_GEAR;
        }

        public UnitDefinition Definition { get; }
        public int Rank { get; }
        public Cell Cell { get; }
        public bool IsWounded { get; }
        public IReadOnlyList<GearPiece> Gear { get; }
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
