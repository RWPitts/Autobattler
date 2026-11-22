using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>One unit placed on the board before the fight.</summary>
    public readonly struct UnitPlacement
    {
        /// <param name="abilityOverride">Replaces the definition's ability when set (the hook gear uses).</param>
        public UnitPlacement(UnitDefinition definition, int starLevel, Cell cell, AbilityDefinition abilityOverride = null)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (starLevel < 1 || starLevel > SimulationRules.MAX_STAR_LEVEL)
            {
                throw new ArgumentOutOfRangeException(nameof(starLevel));
            }

            Definition = definition;
            StarLevel = starLevel;
            Cell = cell;
            AbilityOverride = abilityOverride;
        }

        public UnitDefinition Definition { get; }
        public int StarLevel { get; }
        public Cell Cell { get; }
        public AbilityDefinition AbilityOverride { get; }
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
