using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class RandomBoardTests
    {
        private static readonly UnitCatalog CATALOG = BalanceTestUnits.Catalog();
        private static readonly int[] FLOORS = { 1, 4, 7, 10, RunRules.BOSS_FLOOR };
        private const int SEEDS = 20;

        [Test]
        public void TheSameSeedGivesTheSameBoard()
        {
            foreach (int floor in FLOORS)
            {
                BoardUnit[] first = RandomBoard.Build(CATALOG, floor, new SeededRandom(7));
                BoardUnit[] second = RandomBoard.Build(CATALOG, floor, new SeededRandom(7));

                Assert.That(Describe(second), Is.EqualTo(Describe(first)), "floor " + floor);
            }
        }

        [Test]
        public void ABoardSpendsAtMostTheUnitGoldAndFitsTheBoardSize()
        {
            foreach (int floor in FLOORS)
            {
                for (int seed = 0; seed < SEEDS; seed++)
                {
                    BoardUnit[] board = RandomBoard.Build(CATALOG, floor, new SeededRandom(seed));

                    Assert.That(board.Sum(unit => unit.Gold), Is.LessThanOrEqualTo(BalanceEconomy.UnitGoldAtFloor(floor)), "gold, floor " + floor + ", seed " + seed);
                    Assert.That(board.Length, Is.InRange(1, BalanceEconomy.BoardSizeAtFloor(floor)), "size, floor " + floor + ", seed " + seed);
                    Assert.That(board.Select(unit => unit.Entry.Id).Distinct().Count(), Is.EqualTo(board.Length), "no unit twice");
                }
            }
        }

        [Test]
        public void EveryUnitIsOfAClassInTheRunsRotation()
        {
            for (int seed = 0; seed < SEEDS; seed++)
            {
                UnitClass[] rotation = ClassRotation.Pick(new SeededRandom(seed));
                BoardUnit[] board = RandomBoard.Build(CATALOG, 7, new SeededRandom(seed));

                Assert.That(board.Select(unit => unit.Entry.Class), Is.SubsetOf(rotation), "seed " + seed);
            }
        }

        [Test]
        public void OnTheFirstFloorOnlyOneGoldUnitsAreBought()
        {
            Assert.That(BalanceEconomy.PartyLevelAtFloor(1), Is.EqualTo(1));
            Assert.That(RunRules.ShopOddsPercent(1, 1), Is.EqualTo(RunRules.PERCENT), "party level 1 only rolls 1 gold cards");
            for (int seed = 0; seed < SEEDS; seed++)
            {
                BoardUnit[] board = RandomBoard.Build(CATALOG, 1, new SeededRandom(seed));

                Assert.That(board.Select(unit => unit.Entry.Price), Is.All.EqualTo(1), "seed " + seed);
            }
        }

        [Test]
        public void EveryUnitsRankComesFromItsFightXpAndTrainingCopies()
        {
            foreach (int floor in FLOORS)
            {
                for (int seed = 0; seed < SEEDS; seed++)
                {
                    foreach (BoardUnit unit in RandomBoard.Build(CATALOG, floor, new SeededRandom(seed)))
                    {
                        Assert.That(unit.Rank, Is.EqualTo(BoardUnit.Trained(unit.Entry, unit.Copies, BalanceEconomy.FightXpBeforeFloor(floor)).Rank));
                    }
                }
            }
        }

        [Test]
        public void ThePartyLevelOfAFloorGivesItsBoardSize()
        {
            foreach (int floor in FLOORS)
            {
                Assert.That(BalanceEconomy.BoardSizeAtFloor(floor), Is.EqualTo(RunRules.BoardSize(BalanceEconomy.PartyLevelAtFloor(floor))));
            }
        }

        [Test]
        public void TheCheckFightsEveryRandomBoardInEveryTrialOnEachMeasuredFloor()
        {
            var groups = new EnemyGroupCatalog(new[]
            {
                BalanceTestUnits.RisingGroup("early", GroupKind.Normal, GroupStage.Early, 1, 1, ("barbarian", 1)),
                BalanceTestUnits.Group("boss", GroupKind.Boss, GroupStage.Late, ("paladin", 5)),
            });

            List<RandomBoardResult> results = new RandomBoardCheck(new BalanceFights(CATALOG, BalanceTestUnits.Definition)).CheckAll(groups);

            Assert.That(results.Select(r => (r.Group.Id, r.Floor)), Is.EqualTo(new[] { ("early", 1), ("early", 4), ("boss", RunRules.BOSS_FLOOR) }));
            Assert.That(results.Select(r => r.Fights), Is.All.EqualTo(BalanceRules.RANDOM_BOARDS * BalanceRules.TRIALS));
            Assert.That(results.Select(r => r.MinWinPercent), Is.EqualTo(new[] { 75, 75, 20 }));
            Assert.That(results.Select(r => r.MaxDrawPercent), Is.EqualTo(new[] { 10, 10, 15 }));
        }

        [Test]
        public void AResultPassesAtExactlyItsMinimumWinsAndMaximumDraws()
        {
            EnemyGroup group = BalanceTestUnits.Group("g", GroupKind.Normal, GroupStage.Early, ("paladin", 1));

            Assert.That(new RandomBoardResult(group, 1, 60, 8, 80, 75, 10).Passes, Is.True, "60 of 80 is 75 percent, 8 of 80 is 10 percent");
            Assert.That(new RandomBoardResult(group, 1, 59, 0, 80, 75, 10).WinsEnough, Is.False, "59 of 80 is 73.75 percent");
            Assert.That(new RandomBoardResult(group, 1, 70, 9, 80, 75, 10).DrawsFewEnough, Is.False, "9 of 80 is 11.25 percent");
        }

        [TestCase(GroupKind.Normal, GroupStage.Early, 75, 10)]
        [TestCase(GroupKind.Normal, GroupStage.Mid, 50, 10)]
        [TestCase(GroupKind.Normal, GroupStage.Late, 35, 10)]
        [TestCase(GroupKind.Elite, GroupStage.Early, 25, 10)]
        [TestCase(GroupKind.Elite, GroupStage.Late, 20, 10)]
        [TestCase(GroupKind.Boss, GroupStage.Late, 20, 15)]
        public void EachKindAndStageHasItsRandomBoardTargets(GroupKind kind, GroupStage stage, int minWin, int maxDraw)
        {
            EnemyGroup group = BalanceTestUnits.Group("g", kind, stage, ("paladin", 1));

            Assert.That(BalanceTargets.MinimumWinPercent(group), Is.EqualTo(minWin));
            Assert.That(BalanceTargets.MaxDrawPercent(group), Is.EqualTo(maxDraw));
        }

        private static string Describe(IEnumerable<BoardUnit> board)
        {
            return string.Join(" ", board.Select(unit => unit.Entry.Id + unit.Rank + "(" + unit.Copies + ")"));
        }
    }
}
