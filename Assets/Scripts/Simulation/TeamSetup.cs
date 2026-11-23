using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>One unit placed on the board before the fight.</summary>
    public readonly struct UnitPlacement
    {
        /// <param name="abilityOverride">Replaces the definition's ability when set (the hook gear uses).</param>
        /// <param name="isWounded">A Wounded unit starts the fight at half its max HP (<see cref="SimulationRules.WoundedStartHp"/>).</param>
        public UnitPlacement(UnitDefinition definition, int rank, Cell cell, AbilityDefinition abilityOverride = null, bool isWounded = false)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (rank < 1 || rank > SimulationRules.MAX_RANK)
            {
                throw new ArgumentOutOfRangeException(nameof(rank));
            }

            Definition = definition;
            Rank = rank;
            Cell = cell;
            AbilityOverride = abilityOverride;
            IsWounded = isWounded;
        }

        public UnitDefinition Definition { get; }
        public int Rank { get; }
        public Cell Cell { get; }
        public AbilityDefinition AbilityOverride { get; }
        public bool IsWounded { get; }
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
