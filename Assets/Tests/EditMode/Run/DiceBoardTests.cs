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
            Assert.That(DiceEconomy.RethrowsBeforeFloor(1), Is.EqualTo(1), "4 gold pay one rethrow at 2; the next costs 3");
            Assert.That(DiceEconomy.RethrowsBeforeFloor(2), Is.EqualTo(2), "the next prep's first is back at 2");
        }

        [Test]
        public void TheFloorsBoardsAreTheSameEveryTimeAndGiveTheExpectedClaims()
        {
            var first = new DiceBoards(CATALOG);
            var second = new DiceBoards(CATALOG);

            Assert.That(first.BoardsOn(4).Count, Is.EqualTo(BalanceRules.RANDOM_BOARDS));
            Assert.That(first.BoardsOn(4).Select(Describe), Is.EqualTo(second.BoardsOn(4).Select(Describe)));
            Assert.That(first.BoardsOn(4).Select(board => board.Length), Is.All.InRange(1, DiceEconomy.BoardSizeAtFloor(4)));
            int total = first.BoardsOn(4).Sum(board => board.Sum(unit => unit.Claims));
            Assert.That(first.ClaimsAtFloor(4), Is.EqualTo((total + BalanceRules.RANDOM_BOARDS / 2) / BalanceRules.RANDOM_BOARDS));
            Assert.That(first.ClaimsAtFloor(10), Is.GreaterThan(first.ClaimsAtFloor(1)));
        }

        [Test]
        public void ABoardUnitIsWorthOneClaimAndOneForEveryTrainingCopy()
        {
            CatalogEntry entry = CATALOG.Entries[0];

            Assert.That(new BoardUnit(entry, 1).Claims, Is.EqualTo(1));
            Assert.That(new BoardUnit(entry, 1, copies: 3).Claims, Is.EqualTo(4));
        }

        [Test]
        public void OnAFullBoardOnlyCopiesOfBoardUnitsAreUsefulAndNothingIsReplaced()
        {
            CatalogEntry[] units = CATALOG.Entries.Take(4).ToArray();
            DiceClaims claims = FullBoardOf(units);

            Assert.That(claims.UsefulFaces(new[] { units[3] }, 3), Is.Empty, "a new unit has no room");
            Assert.That(claims.UsefulFaces(new[] { units[2] }, 3), Is.EqualTo(new[] { units[2] }), "a copy of a board unit below the top rank");

            claims.Claim(units[2]);
            BoardUnit[] board = claims.Board();

            Assert.That(board.Select(unit => unit.Entry), Is.EqualTo(units.Take(3)));
            Assert.That(board.Sum(unit => unit.Claims), Is.EqualTo(5), "2 + 1 + 1 claims, and one more copy");
        }

        [Test]
        public void ADiceBoardDrawsOnlyFromTheActsPool()
        {
            var catalog = new UnitCatalog(CATALOG.Entries.Select((entry, index) => new CatalogEntry(entry.Id, index % 2 == 0 ? 1 : 4, entry.Class)).ToList());

            for (int seed = 0; seed < SEEDS; seed++)
            {
                foreach (BoardUnit unit in DiceBoard.Build(catalog, 7, new SeededRandom(seed)))
                {
                    Assert.That(unit.Entry.IsInPool(RunRules.CURRENT_ACT), Is.True, "seed " + seed);
                }
            }
        }

        /// <summary>A size-3 board of the first three given units, the first of them with one copy.</summary>
        private static DiceClaims FullBoardOf(CatalogEntry[] units)
        {
            var claims = new DiceClaims(0);
            claims.Claim(units[0]);
            claims.Claim(units[0]);
            claims.Claim(units[1]);
            claims.Claim(units[2]);
            return claims;
        }

        private static string Describe(IEnumerable<BoardUnit> board)
        {
            return string.Join(" ", board.Select(unit => unit.Entry.Id + unit.Rank + "(" + unit.Copies + ")"));
        }
    }
}
