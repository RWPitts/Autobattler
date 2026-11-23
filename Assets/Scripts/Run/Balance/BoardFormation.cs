using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Places a list of units on one half of the board the way a sensible player would: melee (range 1) in the front
    /// row, range 2 to 3 behind it, longer range in the back row, left to right in the order given. The variant (0 to 4)
    /// moves the units along their rows: 0 centred, 1 and 2 shifted a column, 3 spread across the row, 4 spread and mirrored.
    /// </summary>
    internal static class BoardFormation
    {
        private const int MIDDLE_RANGE = 3;
        private const int FRONT_RANGE = 1;

        public static TeamSetup Place(IReadOnlyList<BoardUnit> units, int variant, Func<string, UnitDefinition> definitionOf, bool enemySide)
        {
            var depths = new List<(BoardUnit unit, UnitDefinition definition)>[SimulationRules.ROWS_PER_TEAM];
            for (int depth = 0; depth < depths.Length; depth++)
            {
                depths[depth] = new List<(BoardUnit, UnitDefinition)>();
            }

            foreach (BoardUnit unit in units)
            {
                UnitDefinition definition = definitionOf(unit.Entry.Id);
                depths[DepthOf(definition)].Add((unit, definition));
            }

            var placements = new List<UnitPlacement>();
            for (int depth = 0; depth < depths.Length; depth++)
            {
                int row = enemySide ? SimulationRules.ROWS_PER_TEAM + depth : SimulationRules.ROWS_PER_TEAM - 1 - depth;
                int[] columns = Columns(depths[depth].Count, variant);
                bool mirrored = variant == 4 && depths[depth].Count > 1;
                for (int i = 0; i < depths[depth].Count; i++)
                {
                    int column = columns[mirrored ? depths[depth].Count - 1 - i : i];
                    (BoardUnit unit, UnitDefinition definition) = depths[depth][i];
                    placements.Add(new UnitPlacement(definition, unit.Rank, new Cell(column, row)));
                }
            }

            return new TeamSetup(placements);
        }

        /// <summary>Places a board on the player's half in one of the named reference formations (see <see cref="ReferenceFormation"/>).</summary>
        public static TeamSetup Place(IReadOnlyList<BoardUnit> units, ReferenceFormation formation, bool mirrored, Func<string, UnitDefinition> definitionOf)
        {
            Cell[] cells = ReferenceFormations.Cells(formation, units.Count, mirrored);
            var placements = new List<UnitPlacement>();
            for (int i = 0; i < units.Count; i++)
            {
                placements.Add(new UnitPlacement(definitionOf(units[i].Entry.Id), units[i].Rank, cells[i]));
            }

            return new TeamSetup(placements);
        }

        /// <summary>0 for the front row, 1 for the middle row, 2 for the back row.</summary>
        private static int DepthOf(UnitDefinition definition)
        {
            if (definition.AttackRange <= FRONT_RANGE)
            {
                return 0;
            }

            return definition.AttackRange <= MIDDLE_RANGE ? 1 : 2;
        }

        /// <summary>The columns (ascending) a row of this many units uses in a formation variant.</summary>
        private static int[] Columns(int count, int variant)
        {
            var columns = new int[count];
            int free = SimulationRules.COLUMNS - count;
            for (int i = 0; i < count; i++)
            {
                if (variant < 3)
                {
                    int shift = variant == 1 ? -1 : variant == 2 ? 1 : 0;
                    int start = Math.Max(0, Math.Min(free, free / 2 + shift));
                    columns[i] = start + i;
                }
                else if (count == 1)
                {
                    columns[i] = variant == 3 ? 1 : SimulationRules.COLUMNS - 2;
                }
                else
                {
                    int last = SimulationRules.COLUMNS - 1;
                    columns[i] = (i * last + (count - 1) / 2) / (count - 1);
                }
            }

            return columns;
        }
    }
}
