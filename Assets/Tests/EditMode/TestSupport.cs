using System.Collections.Generic;
using System.Linq;

namespace Autobattler.Simulation.Tests
{
    internal static class TestSupport
    {
        public const int ANY_UNIT = -2;

        public static UnitPlacement Place(UnitDefinition definition, int column, int row, int rank = 1, IReadOnlyList<GearPiece> gear = null)
        {
            return new UnitPlacement(definition, rank, new Cell(column, row), gear);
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
            return new TeamSetup(team.Placements.Select(p => Mirrored(p)));
        }

        private static UnitPlacement Mirrored(UnitPlacement placement)
        {
            var mirrored = new UnitPlacement(placement.Definition, placement.Rank, MirrorCell(placement.Cell), placement.Gear);
            return placement.StartsAtHalfHp ? mirrored.StartingAtHalfHp() : mirrored;
        }

        public static string Describe(BattleEvent e, int unitId, int otherUnitId, Cell from, Cell to)
        {
            return string.Join("|", e.Tick, e.Type, unitId, otherUnitId, e.Amount, e.IsCrit, e.DamageType, e.Status, from, to, e.Winner);
        }

        /// <summary>The event as its mirror twin would be: units swapped with their mirror units, cells reflected, for a fight of two teams of <paramref name="teamSize"/> placed units.</summary>
        public static string DescribeMirrored(BattleResult result, BattleEvent e, int teamSize)
        {
            bool hasCells = e.Type == BattleEventType.Moved || e.Type == BattleEventType.ChargeStarted || e.Type == BattleEventType.ChargeEnded || e.Type == BattleEventType.Summoned;
            Cell from = hasCells ? MirrorCell(e.From) : e.From;
            Cell to = hasCells ? MirrorCell(e.To) : e.To;
            return Describe(e, MirrorUnitId(result, e.UnitId, teamSize), MirrorUnitId(result, e.OtherUnitId, teamSize), from, to);
        }

        /// <summary>
        /// The id of the mirror unit: team A's placed units and team B's swap places; a grown unit (a treant or a thornbush) maps to the one of the
        /// same kind the mirror summoner grew on the same tick.
        /// </summary>
        public static int MirrorUnitId(BattleResult result, int id, int teamSize)
        {
            if (id < 0)
            {
                return id;
            }

            if (id < 2 * teamSize)
            {
                return id < teamSize ? id + teamSize : id - teamSize;
            }

            BattleEvent grown = result.Events.First(e => e.Type == BattleEventType.Summoned && e.UnitId == id);
            int mirrorSummoner = MirrorUnitId(result, grown.OtherUnitId, teamSize);
            return result.Events.First(e => e.Type == BattleEventType.Summoned && e.Tick == grown.Tick && e.OtherUnitId == mirrorSummoner
                && e.IsThornbush == grown.IsThornbush).UnitId;
        }

        public static List<BattleEvent> EventsOf(BattleResult result, BattleEventType type, int unitId = ANY_UNIT)
        {
            return result.Events.Where(e => e.Type == type && (unitId == ANY_UNIT || e.UnitId == unitId)).ToList();
        }

        /// <summary>Random teams for the determinism and speed tests: n distinct cells in a half, a random unit type and rank each.</summary>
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
                placements.Add(new UnitPlacement(types[random.NextInt(types.Count)], 1 + random.NextInt(SimulationRules.MAX_RANK), cell));
            }

            return new TeamSetup(placements);
        }
    }
}
