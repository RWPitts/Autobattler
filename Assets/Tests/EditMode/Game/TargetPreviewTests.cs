using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>The prep screen's first-target lines and the "what if I dropped it there" copies of the player's team.</summary>
    public class TargetPreviewTests
    {
        private static readonly UnitDefinition SHOOTER = new UnitDefinition("Shooter", maxHp: 1000000, attackDamage: 1, attackRange: 6);

        private static UnitPlacement Place(int column, int row, int starLevel = 1)
        {
            return new UnitPlacement(SHOOTER, starLevel, new Cell(column, row));
        }

        private static TeamSetup TeamOf(params UnitPlacement[] placements)
        {
            return new TeamSetup(placements);
        }

        private static Cell? TargetOf(List<TargetLine> lines, Cell from)
        {
            foreach (TargetLine line in lines)
            {
                if (line.From == from)
                {
                    return line.To;
                }
            }

            return null;
        }

        [Test]
        public void EveryUnitGetsALineToItsFirstTarget()
        {
            TeamSetup player = TeamOf(Place(3, 2));
            TeamSetup enemy = TeamOf(Place(3, 5), Place(5, 3));

            List<TargetLine> lines = TargetPreview.LinesOf(player, enemy);

            Assert.That(lines.Count, Is.EqualTo(3));
            Assert.That(TargetOf(lines, new Cell(3, 2)), Is.EqualTo(new Cell(5, 3)), "the player's unit picks the nearer enemy");
            Assert.That(TargetOf(lines, new Cell(3, 5)), Is.EqualTo(new Cell(3, 2)));
            Assert.That(TargetOf(lines, new Cell(5, 3)), Is.EqualTo(new Cell(3, 2)));
        }

        [Test]
        public void LinesRememberWhichTeamTheyStartAt()
        {
            List<TargetLine> lines = TargetPreview.LinesOf(TeamOf(Place(3, 2)), TeamOf(Place(3, 3)));

            Assert.That(lines.Single(l => l.From == new Cell(3, 2)).Team, Is.EqualTo(Team.TeamA));
            Assert.That(lines.Single(l => l.From == new Cell(3, 3)).Team, Is.EqualTo(Team.TeamB));
        }

        [Test]
        public void NoEnemyMeansNoLines()
        {
            Assert.That(TargetPreview.LinesOf(TeamOf(Place(3, 2)), TeamOf()), Is.Empty);
            Assert.That(TargetPreview.LinesOf(TeamOf(), TeamOf(Place(3, 3))), Is.Empty);
        }

        [Test]
        public void ATieGoesToTheFrontMostRowThenTheLowestColumn()
        {
            TeamSetup player = TeamOf(Place(3, 2));

            Assert.That(TargetOf(TargetPreview.LinesOf(player, TeamOf(Place(6, 3), Place(3, 5))), new Cell(3, 2)), Is.EqualTo(new Cell(6, 3)));
            Assert.That(TargetOf(TargetPreview.LinesOf(player, TeamOf(Place(4, 5), Place(2, 5))), new Cell(3, 2)), Is.EqualTo(new Cell(2, 5)));
        }

        [Test]
        public void MovingAUnitOnTheBoardChangesItsLineAndNotTheOriginalTeam()
        {
            TeamSetup enemy = TeamOf(Place(0, 3), Place(6, 5));
            TeamSetup player = TeamOf(Place(0, 0), Place(6, 2));

            TeamSetup moved = HypotheticalPlacement.MovedOnBoard(player, new Cell(0, 0), new Cell(5, 1));

            Assert.That(TargetOf(TargetPreview.LinesOf(player, enemy), new Cell(0, 0)), Is.EqualTo(new Cell(0, 3)), "before: the unit in the corner picks the enemy beside it");
            Assert.That(TargetOf(TargetPreview.LinesOf(moved, enemy), new Cell(5, 1)), Is.EqualTo(new Cell(6, 5)), "after: from (5,1) the enemy at (6,5) is 4 away and the one at (0,3) is 5");
            Assert.That(player.Placements.Select(p => p.Cell), Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(6, 2) }), "the real team is untouched");
        }

        [Test]
        public void MovingOntoAnotherUnitSwapsTheTwo()
        {
            var tank = new UnitDefinition("Tank", maxHp: 1, attackDamage: 1);
            TeamSetup player = TeamOf(Place(0, 0), new UnitPlacement(tank, 2, new Cell(4, 2)));

            TeamSetup moved = HypotheticalPlacement.MovedOnBoard(player, new Cell(0, 0), new Cell(4, 2));

            UnitPlacement shooter = moved.Placements.Single(p => p.Definition == SHOOTER);
            UnitPlacement swapped = moved.Placements.Single(p => p.Definition == tank);
            Assert.That(shooter.Cell, Is.EqualTo(new Cell(4, 2)));
            Assert.That(swapped.Cell, Is.EqualTo(new Cell(0, 0)));
            Assert.That(swapped.StarLevel, Is.EqualTo(2), "the star level goes with the unit");
        }

        [Test]
        public void ABenchUnitPlacedOnAnEmptyCellJoinsTheBoard()
        {
            TeamSetup player = TeamOf(Place(0, 0));

            TeamSetup placed = HypotheticalPlacement.WithBenchUnitPlaced(player, Place(3, 1));

            Assert.That(placed.Placements.Select(p => p.Cell), Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(3, 1) }));
            Assert.That(player.Placements.Count, Is.EqualTo(1));
        }

        [Test]
        public void ABenchUnitPlacedOnAnOccupiedCellSendsThatUnitBackToTheBench()
        {
            TeamSetup player = TeamOf(Place(0, 0), Place(3, 1));

            TeamSetup placed = HypotheticalPlacement.WithBenchUnitPlaced(player, Place(3, 1, starLevel: 3));

            Assert.That(placed.Placements.Count, Is.EqualTo(2));
            Assert.That(placed.Placements.Single(p => p.Cell == new Cell(3, 1)).StarLevel, Is.EqualTo(3));
        }

        [Test]
        public void ThePreviewOfAMovedUnitMatchesWhatAFightWithItThereDoes()
        {
            TeamSetup enemy = TeamOf(Place(1, 3), Place(5, 4), Place(3, 5));
            TeamSetup player = TeamOf(Place(0, 0), Place(6, 0), Place(3, 2));

            for (int column = 0; column < SimulationRules.COLUMNS; column++)
            {
                var target = new Cell(column, 1);
                TeamSetup moved = HypotheticalPlacement.MovedOnBoard(player, new Cell(0, 0), target);
                List<TargetLine> lines = TargetPreview.LinesOf(moved, enemy);

                BattleResult fight = BattleEngine.Simulate(1, moved, enemy);
                int unitId = moved.Placements.ToList().FindIndex(p => p.Cell == target);
                int realTargetId = fight.Events.First(e => e.Type == BattleEventType.Attacked && e.UnitId == unitId).OtherUnitId;
                Cell realTarget = enemy.Placements[realTargetId - moved.Placements.Count].Cell;

                Assert.That(TargetOf(lines, target), Is.EqualTo(realTarget), "the unit dropped on column " + column);
            }
        }
    }
}
