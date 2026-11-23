using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class ReferenceBoardTests
    {
        private static readonly UnitCatalog CATALOG = BalanceTestUnits.Catalog();

        private static int Gold(IEnumerable<BoardUnit> board)
        {
            return board.Sum(unit => unit.Gold);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void AUnitCostsItsPriceTimesTheCopiesMergedIntoIt(int price)
        {
            var entry = new CatalogEntry("x", price, UnitClass.Rogue);

            Assert.That(new BoardUnit(entry, 1).Gold, Is.EqualTo(price));
            Assert.That(new BoardUnit(entry, 2).Gold, Is.EqualTo(price * 3));
            Assert.That(new BoardUnit(entry, 3).Gold, Is.EqualTo(price * 9));
        }

        [TestCase(0)]
        [TestCase(4)]
        public void AUnitNeedsAStarLevelOfOneToThree(int star)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardUnit(CATALOG.Entries[0], star));
        }

        [Test]
        public void EveryArchetypeGrowsInGoldFromOneUnitToAFullBoardOfThreeStars()
        {
            foreach (ReferenceArchetype archetype in ReferenceArchetype.All)
            {
                List<BoardUnit[]> path = archetype.PurchasePath(CATALOG, 6).ToList();

                Assert.That(path[0].Length, Is.EqualTo(1), archetype.Name);
                Assert.That(path.Count, Is.EqualTo(6 + 6 + 6), archetype.Name + ": 6 purchases, 6 two-star upgrades, 6 three-star upgrades");
                Assert.That(path[path.Count - 1].All(unit => unit.StarLevel == 3), Is.True, archetype.Name);
                for (int i = 1; i < path.Count; i++)
                {
                    Assert.That(Gold(path[i]), Is.GreaterThan(Gold(path[i - 1])), archetype.Name + " step " + i);
                }
            }
        }

        [Test]
        public void ABoardNeverHoldsMoreUnitsThanTheBoardSize()
        {
            foreach (ReferenceArchetype archetype in ReferenceArchetype.All)
            {
                foreach (BoardUnit[] board in archetype.PurchasePath(CATALOG, 4))
                {
                    Assert.That(board.Length, Is.LessThanOrEqualTo(4), archetype.Name);
                }
            }
        }

        [Test]
        public void AClassTheCatalogLacksIsLeftOut()
        {
            var withoutCleric = new UnitCatalog(CATALOG.Entries.Where(entry => entry.Class != UnitClass.Cleric));
            var archetype = new ReferenceArchetype("test", UnitClass.Paladin, UnitClass.Cleric, UnitClass.Ranger);

            BoardUnit[] full = archetype.PurchasePath(withoutCleric, 6).First(board => board.Length == 2);

            Assert.That(full.Select(unit => unit.Entry.Class), Is.EqualTo(new[] { UnitClass.Paladin, UnitClass.Ranger }));
        }

        [Test]
        public void ATallyWinsWithAMajorityOfTheTrials()
        {
            var tally = new TrialTally();
            tally = tally.Add(FightOutcome.Win).Add(FightOutcome.Draw).Add(FightOutcome.Win);
            Assert.That(tally.IsWon, Is.False);

            tally = tally.Add(FightOutcome.Win);

            Assert.That(tally.IsWon, Is.True);
            Assert.That((tally.Wins, tally.Draws, tally.Losses), Is.EqualTo((3, 1, 0)));
            Assert.That(tally.ToString(), Is.EqualTo("3-0-1"));
        }
    }
}
