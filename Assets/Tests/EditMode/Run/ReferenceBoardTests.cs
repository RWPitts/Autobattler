using System;
using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class ReferenceBoardTests
    {
        private static readonly UnitCatalog CATALOG = BalanceTestUnits.Catalog();

        private static int TierPoints(IEnumerable<BoardUnit> board)
        {
            return board.Sum(unit => unit.TierPoints);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void AUnitIsWorthItsTierAndAgainForEveryTrainingCopy(int tier)
        {
            var entry = new CatalogEntry("x", tier, UnitClass.Rogue);

            Assert.That(new BoardUnit(entry, 1).TierPoints, Is.EqualTo(tier));
            Assert.That(new BoardUnit(entry, 2, 1).TierPoints, Is.EqualTo(tier * 2));
            Assert.That(new BoardUnit(entry, 3, 4).TierPoints, Is.EqualTo(tier * 5));
        }

        [Test]
        public void ATrainedUnitsRankFollowsTheXpOfItsCopiesAndItsFights()
        {
            var entry = new CatalogEntry("x", 1, UnitClass.Rogue);

            Assert.That(BoardUnit.Trained(entry, 0, 0).Rank, Is.EqualTo(1));
            Assert.That(BoardUnit.Trained(entry, 2, 0).Rank, Is.EqualTo(2), "two copies are 10 XP");
            Assert.That(BoardUnit.Trained(entry, 2, 5).Rank, Is.EqualTo(3), "10 XP and 5 from fights is 15, rank 3");
            Assert.That(BoardUnit.Trained(entry, 2, 0).Copies, Is.EqualTo(2));
        }

        [TestCase(0)]
        [TestCase(SimulationRules.MAX_RANK + 1)]
        public void AUnitNeedsARankOfOneToTwentySeven(int rank)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardUnit(CATALOG.Entries[0], rank));
        }

        [Test]
        public void EveryArchetypeGrowsInGoldFromOneUnitToAFullBoardOfTrainedUnits()
        {
            foreach (ReferenceArchetype archetype in ReferenceArchetype.All)
            {
                List<BoardUnit[]> path = archetype.PurchasePath(CATALOG, 6, 0).ToList();

                Assert.That(path[0].Length, Is.EqualTo(1), archetype.Name);
                Assert.That(path[5].Length, Is.EqualTo(6), archetype.Name + ": six purchases fill the board");
                Assert.That(path[5].All(unit => unit.Copies == 0), Is.True, archetype.Name);
                Assert.That(path[6].Count(unit => unit.Copies == 1), Is.EqualTo(1), archetype.Name + ": then one training copy at a time");
                Assert.That(path[path.Count - 1].All(unit => unit.Copies > 0), Is.True, archetype.Name);
                for (int i = 1; i < path.Count; i++)
                {
                    Assert.That(TierPoints(path[i]), Is.GreaterThan(TierPoints(path[i - 1])), archetype.Name + " step " + i);
                }
            }
        }

        [Test]
        public void EveryUnitOfABoardHasTheFightXpOfAUnitFieldedSinceFloorOne()
        {
            ReferenceArchetype archetype = ReferenceArchetype.All[0];

            BoardUnit[] board = archetype.PurchasePath(CATALOG, 3, 15).First(b => b.Length == 3);

            Assert.That(board.All(unit => unit.Rank == 3), Is.True, "15 XP is rank 3");
        }

        [Test]
        public void ABoardNeverHoldsMoreUnitsThanTheBoardSize()
        {
            foreach (ReferenceArchetype archetype in ReferenceArchetype.All)
            {
                foreach (BoardUnit[] board in archetype.PurchasePath(CATALOG, 4, 0))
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

            BoardUnit[] full = archetype.PurchasePath(withoutCleric, 6, 0).First(board => board.Length == 2);

            Assert.That(full.Select(unit => unit.Entry.Class), Is.EqualTo(new[] { UnitClass.Paladin, UnitClass.Ranger }));
        }

        [Test]
        public void ATallyWinsWithAMajorityOfTheTrials()
        {
            var tally = new TrialTally();
            tally = tally.Add(FightOutcome.Win).Add(FightOutcome.Loss).Add(FightOutcome.Win);
            Assert.That(tally.IsWon, Is.False);

            tally = tally.Add(FightOutcome.Win);

            Assert.That(tally.IsWon, Is.True);
            Assert.That((tally.Wins, tally.Draws, tally.Losses), Is.EqualTo((3, 0, 1)));
            Assert.That(tally.ToString(), Is.EqualTo("3-1"));
        }
    }
}
