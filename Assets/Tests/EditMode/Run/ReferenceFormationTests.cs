using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>The balance report's reference formations: where each one stands a board of 3 to 6 units on the player's half.</summary>
    public class ReferenceFormationTests
    {
        private const int FRONT_ROW = 2;
        private const int BACK_ROW = 0;

        private static Cell[] Cells(ReferenceFormation formation, int count, bool mirrored = false)
        {
            return ReferenceFormations.Cells(formation, count, mirrored);
        }

        [Test]
        public void EveryFormationPutsEveryUnitOnItsOwnCellOfThePlayersHalf()
        {
            foreach (ReferenceFormation formation in ReferenceFormations.ALL)
            {
                for (int count = 3; count <= 6; count++)
                {
                    foreach (bool mirrored in new[] { false, true })
                    {
                        Cell[] cells = Cells(formation, count, mirrored);
                        string label = formation + " x" + count + (mirrored ? " mirrored" : string.Empty);

                        Assert.That(cells.Length, Is.EqualTo(count), label);
                        Assert.That(cells.Distinct().Count(), Is.EqualTo(count), label + " shares a cell");
                        Assert.That(cells.All(cell => cell.Row >= 0 && cell.Row < SimulationRules.ROWS_PER_TEAM
                            && cell.Column >= 0 && cell.Column < SimulationRules.COLUMNS), Is.True, label + " is off the player's half");
                    }
                }
            }
        }

        [Test]
        public void MirroringFlipsTheLanesAndKeepsTheRows()
        {
            foreach (ReferenceFormation formation in ReferenceFormations.ALL)
            {
                Cell[] plain = Cells(formation, 5);
                Cell[] mirrored = Cells(formation, 5, true);

                for (int i = 0; i < plain.Length; i++)
                {
                    Assert.That(mirrored[i].Row, Is.EqualTo(plain[i].Row), formation.ToString());
                    Assert.That(mirrored[i].Column, Is.EqualTo(SimulationRules.COLUMNS - 1 - plain[i].Column), formation.ToString());
                }
            }
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void FrontHeavyHasTwoThirdsOfItsUnitsInTheFrontRowAndNoneInTheBackRow(int count)
        {
            Cell[] cells = Cells(ReferenceFormation.FrontHeavy, count);

            Assert.That(cells.Count(cell => cell.Row == FRONT_ROW) * 3, Is.GreaterThanOrEqualTo(count * 2));
            Assert.That(cells.Any(cell => cell.Row == BACK_ROW), Is.False);
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void BackHeavyHasMostOfItsUnitsInTheBackRowAndAtLeastOneInTheFront(int count)
        {
            Cell[] cells = Cells(ReferenceFormation.BackHeavy, count);

            Assert.That(cells.Count(cell => cell.Row == BACK_ROW) * 3, Is.GreaterThanOrEqualTo(count * 2));
            Assert.That(cells.Any(cell => cell.Row == FRONT_ROW), Is.True);
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void SpreadKeepsEveryUnitAwayFromEveryOther(int count)
        {
            Cell[] cells = Cells(ReferenceFormation.Spread, count);

            for (int a = 0; a < cells.Length; a++)
            {
                for (int b = a + 1; b < cells.Length; b++)
                {
                    int distance = System.Math.Max(System.Math.Abs(cells[a].Column - cells[b].Column), System.Math.Abs(cells[a].Row - cells[b].Row));
                    Assert.That(distance, Is.GreaterThanOrEqualTo(2), cells[a] + " and " + cells[b] + " touch");
                }
            }
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void EdgeStackPacksEveryUnitIntoTheTwoLanesAgainstTheTopEdge(int count)
        {
            Cell[] cells = Cells(ReferenceFormation.EdgeStack, count);

            Assert.That(cells.All(cell => cell.Column <= 1), Is.True);
        }

        [Test]
        public void ABoardInAFormationIsPlacedWithItsOwnRanksAndUnits()
        {
            var board = new[]
            {
                new BoardUnit(new CatalogEntry("paladin", 2, UnitClass.Paladin), 3),
                new BoardUnit(new CatalogEntry("wizard", 3, UnitClass.Wizard), 2),
                new BoardUnit(new CatalogEntry("ranger", 1, UnitClass.Ranger), 1),
            };

            TeamSetup team = BoardFormation.Place(board, ReferenceFormation.EdgeStack, false, BalanceTestUnits.Definition);

            Assert.That(team.Placements.Count, Is.EqualTo(3));
            Assert.That(team.Placements.Select(p => p.Rank).ToArray(), Is.EqualTo(new[] { 3, 2, 1 }));
            Assert.That(team.Placements[0].Definition.Name, Is.EqualTo("paladin"));
        }
    }
}
