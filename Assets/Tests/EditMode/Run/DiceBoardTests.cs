using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class DiceBoardTests
    {
        private static readonly UnitCatalog CATALOG = BalanceTestUnits.Catalog();
        private static readonly int[] FLOORS = { 1, 2, 4, 7, 10, RunRules.BOSS_FLOOR };
        private const int SEEDS = 20;

        [Test]
        public void TheSameSeedGivesTheSameBoard()
        {
            foreach (int floor in FLOORS)
            {
                BoardUnit[] first = DiceBoard.Build(CATALOG, floor, new SeededRandom(7));
                BoardUnit[] second = DiceBoard.Build(CATALOG, floor, new SeededRandom(7));

                Assert.That(Describe(second), Is.EqualTo(Describe(first)), "floor " + floor);
            }
        }

        [Test]
        public void ABoardFitsTheDiceBoardSizeAndClaimsAtMostTheRollsSoFar()
        {
            foreach (int floor in FLOORS)
            {
                for (int seed = 0; seed < SEEDS; seed++)
                {
                    BoardUnit[] board = DiceBoard.Build(CATALOG, floor, new SeededRandom(seed));

                    Assert.That(board.Length, Is.InRange(1, DiceEconomy.BoardSizeAtFloor(floor)), "size, floor " + floor + ", seed " + seed);
                    Assert.That(board.Sum(unit => 1 + unit.Copies), Is.LessThanOrEqualTo(DiceEconomy.ClaimsByFloor(floor)), "claims, floor " + floor + ", seed " + seed);
                    Assert.That(board.Select(unit => unit.Entry.Id).Distinct().Count(), Is.EqualTo(board.Length), "no unit twice");
                }
            }
        }

        [Test]
        public void EveryUnitIsOfAClassInTheRunsRotationAndRankedByFightXpAndCopies()
        {
            for (int seed = 0; seed < SEEDS; seed++)
            {
                UnitClass[] rotation = ClassRotation.Pick(new SeededRandom(seed));
                foreach (BoardUnit unit in DiceBoard.Build(CATALOG, 7, new SeededRandom(seed)))
                {
                    Assert.That(rotation, Does.Contain(unit.Entry.Class), "seed " + seed);
                    Assert.That(unit.Rank, Is.EqualTo(BoardUnit.Trained(unit.Entry, unit.Copies, BalanceEconomy.FightXpBeforeFloor(7)).Rank));
                }
            }
        }

        [Test]
        public void TheDiceEconomyFollowsTheDiceGoldAndRolls()
        {
            int[] floors = Enumerable.Range(1, 6).ToArray();

            Assert.That(floors.Select(DiceEconomy.GoldBeforeFloor), Is.EqualTo(new[] { 3, 5, 7, 10, 13, 16 }));
            Assert.That(floors.Select(DiceEconomy.ClaimsByFloor), Is.EqualTo(new[] { 5, 8, 11, 14, 17, 20 }));
            Assert.That(DiceEconomy.XpBoughtBeforeFloor(1), Is.EqualTo(0), "1 of 3 gold set aside for XP buys nothing");
            Assert.That(DiceEconomy.RethrowsBeforeFloor(1), Is.EqualTo(1), "2 of 3 gold pay one rethrow");
            Assert.That(DiceEconomy.PartyLevelAtFloor(1), Is.EqualTo(1));
        }

        [Test]
        public void TheDiceCheckBuildsDiceBoardsFromTheSameSeedsAndLeavesTheShopCheckAlone()
        {
            var fights = new BalanceFights(CATALOG, BalanceTestUnits.Definition);
            var shop = new RandomBoardCheck(fights);
            var dice = new RandomBoardCheck(fights, RunMode.Dice);
            var plain = new RandomBoardCheck(fights, RunMode.Shop);

            Assert.That(shop.BoardsOn(4).Select(Describe), Is.EqualTo(plain.BoardsOn(4).Select(Describe)));
            Assert.That(dice.BoardsOn(4).Select(board => board.Length), Is.All.InRange(1, DiceEconomy.BoardSizeAtFloor(4)));
            Assert.That(dice.BoardsOn(4).Select(Describe), Is.Not.EqualTo(shop.BoardsOn(4).Select(Describe)));
        }

        private static string Describe(IEnumerable<BoardUnit> board)
        {
            return string.Join(" ", board.Select(unit => unit.Entry.Id + unit.Rank + "(" + unit.Copies + ")"));
        }
    }
}
