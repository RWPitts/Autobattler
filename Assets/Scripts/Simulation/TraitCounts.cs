using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// One team's origins: how many different units (told apart by name) of each origin it placed. Two copies of a unit count
    /// once; units grown in the fight never count, nor does a unit without an origin. Classes are not counted: each unit has its
    /// class's rule itself (see <see cref="BattleState.HasClassRule"/>).
    /// </summary>
    public sealed class TraitCounts
    {
        private static readonly int ORIGIN_SLOTS = Enum.GetValues(typeof(UnitOrigin)).Length;

        private readonly int[] origins = new int[ORIGIN_SLOTS];

        private TraitCounts(IReadOnlyList<UnitPlacement> placements)
        {
            var counted = new HashSet<string>();
            foreach (UnitPlacement placement in placements)
            {
                UnitDefinition definition = placement.Definition;
                if (!counted.Add(definition.Name))
                {
                    continue;
                }

                if (definition.Origin != UnitOrigin.None)
                {
                    origins[(int)definition.Origin]++;
                }
            }
        }

        /// <summary>The traits of a team as it would start a fight, so the prep screen can show them without one.</summary>
        public static TraitCounts For(TeamSetup team)
        {
            if (team == null)
            {
                throw new ArgumentNullException(nameof(team));
            }

            return new TraitCounts(team.Placements);
        }

        /// <summary>How many different units of the origin the team placed; 0 for None.</summary>
        public int OriginCount(UnitOrigin origin)
        {
            return origin == UnitOrigin.None ? 0 : origins[(int)origin];
        }

        /// <summary>Whether the team reaches the origin's breakpoint (see <see cref="TraitRules.ORIGIN_SMALL"/> and <see cref="TraitRules.ORIGIN_FULL"/>).</summary>
        public bool HasOrigin(UnitOrigin origin, int breakpoint)
        {
            return origin != UnitOrigin.None && OriginCount(origin) >= breakpoint;
        }
    }
}
