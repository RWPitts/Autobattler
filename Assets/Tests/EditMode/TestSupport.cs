using System.Collections.Generic;
using System.Linq;

namespace Autobattler.Simulation.Tests
{
    internal static class TestSupport
    {
        public const int ANY_UNIT = -2;

        public static UnitPlacement Place(UnitDefinition definition, int column, int row, int starLevel = 1, AbilityDefinition abilityOverride = null)
        {
            return new UnitPlacement(definition, starLevel, new Cell(column, row), abilityOverride);
        }

        public static TeamSetup TeamOf(params UnitPlacement[] placements)
        {
            return new TeamSetup(placements);
        }

        public static BattleResult Fight(TeamSetup teamA, TeamSetup teamB, int seed = 1)
        {
            return BattleEngine.Simulate(seed, teamA, teamB);
        }

        public static Cell MirrorCell(Cell cell)
        {
            return new Cell(cell.Column, SimulationRules.ROWS - 1 - cell.Row);
        }

        /// <summary>The setup reflected across the midline: row r becomes 5 - r, columns stay.</summary>
        public static TeamSetup Mirror(TeamSetup team)
        {
            return new TeamSetup(team.Placements.Select(p => new UnitPlacement(p.Definition, p.StarLevel, MirrorCell(p.Cell), p.AbilityOverride)));
        }

        public static List<BattleEvent> EventsOf(BattleResult result, BattleEventType type, int unitId = ANY_UNIT)
        {
            return result.Events.Where(e => e.Type == type && (unitId == ANY_UNIT || e.UnitId == unitId)).ToList();
        }

        /// <summary>Random teams for the determinism and speed tests: n distinct cells in a half, a random unit type and star each.</summary>
        public static TeamSetup RandomTeam(SeededRandom random, int firstRow, int unitCount)
        {
            var cells = new List<Cell>();
            for (int row = firstRow; row < firstRow + SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    cells.Add(new Cell(column, row));
                }
            }

            IReadOnlyList<UnitDefinition> types = TestUnits.AllTypes();
            var placements = new List<UnitPlacement>();
            for (int i = 0; i < unitCount; i++)
            {
                int pick = random.NextInt(cells.Count);
                Cell cell = cells[pick];
                cells.RemoveAt(pick);
                placements.Add(new UnitPlacement(types[random.NextInt(types.Count)], 1 + random.NextInt(SimulationRules.MAX_STAR_LEVEL), cell));
            }

            return new TeamSetup(placements);
        }
    }
}
