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
        public void TheDiceEconomyFollowsTheRecruitingShareOfTheGoldAndTheRolls()
        {
            int[] floors = Enumerable.Range(1, 6).ToArray();

            Assert.That(floors.Select(DiceEconomy.GoldBeforeFloor), Is.EqualTo(new[] { 4, 6, 9, 12, 16, 20 }));
            Assert.That(floors.Select(DiceEconomy.ClaimsByFloor), Is.EqualTo(new[] { 7, 10, 13, 16, 19, 22 }));
            Assert.That(DiceEconomy.XpBoughtBeforeFloor(1), Is.EqualTo(0), "2 of 4 gold set aside for XP buys nothing");
            Assert.That(DiceEconomy.RethrowsBeforeFloor(1), Is.EqualTo(1), "2 of 4 gold pay one rethrow");
            Assert.That(DiceEconomy.PartyLevelAtFloor(1), Is.EqualTo(1));
        }

        [Test]
        public void TheFloorsBoardsAreTheSameEveryTimeAndGiveTheExpectedTierPoints()
        {
            var first = new DiceBoards(CATALOG);
            var second = new DiceBoards(CATALOG);

            Assert.That(first.BoardsOn(4).Count, Is.EqualTo(BalanceRules.RANDOM_BOARDS));
            Assert.That(first.BoardsOn(4).Select(Describe), Is.EqualTo(second.BoardsOn(4).Select(Describe)));
            Assert.That(first.BoardsOn(4).Select(board => board.Length), Is.All.InRange(1, DiceEconomy.BoardSizeAtFloor(4)));
            int total = first.BoardsOn(4).Sum(board => board.Sum(unit => unit.TierPoints));
            Assert.That(first.TierPointsAtFloor(4), Is.EqualTo((total + BalanceRules.RANDOM_BOARDS / 2) / BalanceRules.RANDOM_BOARDS));
            Assert.That(first.TierPointsAtFloor(10), Is.GreaterThan(first.TierPointsAtFloor(1)));
        }

        [Test]
        public void OnAFullBoardABetterNewUnitReplacesTheCheapestUnitWithTheFewestCopies()
        {
            CatalogEntry[] cheap = CATALOG.Entries.Where(entry => entry.Tier == 1).ToArray();
            CatalogEntry better = CATALOG.Entries.First(entry => entry.Tier == 2);
            DiceClaims claims = FullBoardOf(cheap);

            Assert.That(claims.UsefulFaces(new[] { better }, 3), Has.Member(better));

            claims.Claim(better, 3);
            BoardUnit[] board = claims.Board();

            Assert.That(board.Length, Is.EqualTo(3));
            Assert.That(board.Select(unit => unit.Entry), Has.Member(better));
            Assert.That(board.Select(unit => unit.Entry), Has.Member(cheap[0]), "the unit with a copy stays");
            Assert.That(board.Select(unit => unit.Entry), Has.No.Member(cheap[1]), "the earliest claimed unit with no copies goes");
        }

        [Test]
        public void OnAFullBoardANewUnitNoHigherTierThanTheLowestIsNotUseful()
        {
            CatalogEntry[] cheap = CATALOG.Entries.Where(entry => entry.Tier == 1).ToArray();
            DiceClaims claims = FullBoardOf(cheap);
            CatalogEntry otherCheap = new CatalogEntry("peasant", 1, UnitClass.Barbarian);

            Assert.That(claims.UsefulFaces(new[] { otherCheap }, 3), Is.Empty);
        }

        [Test]
        public void OnAFullBoardACopyOfABoardUnitBelowTheTopRankIsUseful()
        {
            CatalogEntry[] cheap = CATALOG.Entries.Where(entry => entry.Tier == 1).ToArray();
            DiceClaims claims = FullBoardOf(cheap);

            Assert.That(claims.UsefulFaces(new[] { cheap[2] }, 3), Is.EqualTo(new[] { cheap[2] }));
        }

        /// <summary>A size-3 board of the first three given units, the first of them with one copy.</summary>
        private static DiceClaims FullBoardOf(CatalogEntry[] units)
        {
            var claims = new DiceClaims(0);
            claims.Claim(units[0], 3);
            claims.Claim(units[0], 3);
            claims.Claim(units[1], 3);
            claims.Claim(units[2], 3);
            return claims;
        }

        private static string Describe(IEnumerable<BoardUnit> board)
        {
            return string.Join(" ", board.Select(unit => unit.Entry.Id + unit.Rank + "(" + unit.Copies + ")"));
        }
    }
}
