using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// One team's traits: how many different units (told apart by name) of each origin and each class it placed. Two copies of a
    /// unit count once; units grown in the fight never count, nor does a unit without an origin or class for that trait.
    /// </summary>
    public sealed class TraitCounts
    {
        private static readonly int ORIGIN_SLOTS = Enum.GetValues(typeof(UnitOrigin)).Length;

        private readonly int[] origins = new int[ORIGIN_SLOTS];
        private readonly int[] classes = new int[SimulationRules.MAX_CLASSES];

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

                if (definition.ClassId != UnitDefinition.NO_CLASS)
                {
                    classes[definition.ClassId]++;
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

        /// <summary>How many different units of the class the team placed; 0 for <see cref="UnitDefinition.NO_CLASS"/>.</summary>
        public int ClassCount(int classId)
        {
            return classId == UnitDefinition.NO_CLASS ? 0 : classes[classId];
        }

        /// <summary>Whether the team reaches the origin's breakpoint (see <see cref="TraitRules.ORIGIN_SMALL"/> and <see cref="TraitRules.ORIGIN_FULL"/>).</summary>
        public bool HasOrigin(UnitOrigin origin, int breakpoint)
        {
            return origin != UnitOrigin.None && OriginCount(origin) >= breakpoint;
        }

        /// <summary>Whether the team reaches the class's breakpoint (see <see cref="TraitRules.CLASS_SMALL"/> and <see cref="TraitRules.CLASS_FULL"/>).</summary>
        public bool HasClass(int classId, int breakpoint)
        {
            return classId != UnitDefinition.NO_CLASS && ClassCount(classId) >= breakpoint;
        }
    }
}
