using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class BoardFormationTests
    {
        private static readonly UnitCatalog CATALOG = BalanceTestUnits.Catalog();

        private static BoardUnit Unit(string id, int rank = 1)
        {
            return new BoardUnit(CATALOG.Find(id), rank);
        }

        [Test]
        public void MeleeStandsInFrontAndLongerRangeBehindOnTheOwnHalf()
        {
            var units = new[] { Unit("barbarian"), Unit("warlock"), Unit("ranger") };

            TeamSetup team = BoardFormation.Place(units, 0, BalanceTestUnits.Definition, false);

            Assert.That(team.Placements[0].Cell.Row, Is.EqualTo(2), "melee");
            Assert.That(team.Placements[1].Cell.Row, Is.EqualTo(1), "range 3");
            Assert.That(team.Placements[2].Cell.Row, Is.EqualTo(0), "range 4");
        }

        [Test]
        public void AnEnemyTeamStandsOnTheOtherHalfWithItsFrontRowFirst()
        {
            var units = new[] { Unit("barbarian"), Unit("warlock"), Unit("ranger") };

            TeamSetup team = BoardFormation.Place(units, 0, BalanceTestUnits.Definition, true);

            Assert.That(team.Placements[0].Cell.Row, Is.EqualTo(3));
            Assert.That(team.Placements[1].Cell.Row, Is.EqualTo(4));
            Assert.That(team.Placements[2].Cell.Row, Is.EqualTo(5));
        }

        [Test]
        public void RanksAreKept()
        {
            TeamSetup team = BoardFormation.Place(new[] { Unit("paladin", 2), Unit("ranger", 7) }, 0, BalanceTestUnits.Definition, false);

            Assert.That(team.Placements[0].Rank, Is.EqualTo(2));
            Assert.That(team.Placements[1].Rank, Is.EqualTo(7));
        }

        [Test]
        public void EveryVariantGivesEveryUnitItsOwnCellOnTheBoard()
        {
            for (int count = 1; count <= SimulationRules.COLUMNS; count++)
            {
                var units = new List<BoardUnit>();
                for (int i = 0; i < count; i++)
                {
                    units.Add(Unit("barbarian"));
                }

                for (int variant = 0; variant < BalanceRules.TRIALS; variant++)
                {
                    TeamSetup team = BoardFormation.Place(units, variant, BalanceTestUnits.Definition, false);
                    var cells = new HashSet<Cell>();
                    foreach (UnitPlacement placement in team.Placements)
                    {
                        Assert.That(placement.Cell.Column, Is.InRange(0, SimulationRules.COLUMNS - 1), "count " + count + " variant " + variant);
                        Assert.That(cells.Add(placement.Cell), Is.True, "count " + count + " variant " + variant);
                    }
                }
            }
        }

        [Test]
        public void TheVariantsMoveThreeUnitsToDifferentColumns()
        {
            var units = new[] { Unit("barbarian"), Unit("barbarian"), Unit("barbarian") };
            var layouts = new HashSet<string>();

            for (int variant = 0; variant < BalanceRules.TRIALS; variant++)
            {
                TeamSetup team = BoardFormation.Place(units, variant, BalanceTestUnits.Definition, false);
                layouts.Add(team.Placements[0].Cell.Column + "," + team.Placements[1].Cell.Column + "," + team.Placements[2].Cell.Column);
            }

            Assert.That(layouts.Count, Is.GreaterThanOrEqualTo(4));
        }
    }
}
