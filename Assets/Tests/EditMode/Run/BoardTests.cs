using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class BoardTests
    {
        /// <summary>Buys one unit of each of the run's first n classes; they land on bench slots 0 to n - 1.</summary>
        private static void BuyDistinct(PrepState prep, int count)
        {
            for (int i = 0; i < count; i++)
            {
                RecruitUnits(prep, UnitId(prep, i), 1);
            }
        }

        [Test]
        public void ABenchUnitMovesToAnEmptyBoardCell()
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 1);
            OwnedUnit unit = prep.Roster.Get(Bench(0));

            MoveOk(prep, Bench(0), Board(6, 2));

            Assert.That(prep.Roster.Get(Board(6, 2)), Is.SameAs(unit));
            Assert.That(prep.Roster.Get(Bench(0)), Is.Null);
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(1));
        }

        [Test]
        public void TheBoardHoldsAtMostTheActsBoardSizeWhateverThePartyLevel()
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 5);
            MoveOk(prep, Bench(0), Board(0, 0));
            MoveOk(prep, Bench(1), Board(1, 0));
            MoveOk(prep, Bench(2), Board(2, 0));
            Assert.That(prep.Party.BoardSize, Is.EqualTo(3));
            OwnedUnit fourth = prep.Roster.Get(Bench(3));
            int version = prep.Version;

            Assert.That(prep.MoveUnit(Bench(3), Board(3, 0)), Is.EqualTo(PrepResult.BoardFull));

            Assert.That(prep.Roster.Get(Bench(3)), Is.SameAs(fourth));
            Assert.That(prep.Roster.Get(Board(3, 0)), Is.Null);
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(3));
            Assert.That(prep.Version, Is.EqualTo(version));

            prep.CompleteFight(FightOutcome.Win);
            Assert.That(prep.Party.Level, Is.EqualTo(2));
            Assert.That(prep.Party.BoardSize, Is.EqualTo(3));
            Assert.That(prep.MoveUnit(Bench(3), Board(3, 0)), Is.EqualTo(PrepResult.BoardFull));
        }

        [Test]
        public void ABenchUnitCanSwapWithABoardUnitWhenTheBoardIsFull()
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 4);
            MoveOk(prep, Bench(0), Board(0, 0));
            MoveOk(prep, Bench(1), Board(1, 0));
            MoveOk(prep, Bench(2), Board(2, 0));
            OwnedUnit onBoard = prep.Roster.Get(Board(2, 0));
            OwnedUnit onBench = prep.Roster.Get(Bench(3));

            MoveOk(prep, Bench(3), Board(2, 0));

            Assert.That(prep.Roster.Get(Board(2, 0)), Is.SameAs(onBench));
            Assert.That(prep.Roster.Get(Bench(3)), Is.SameAs(onBoard));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(3));
        }

        [Test]
        public void MovingOntoAnOccupiedBoardCellSwapsTheTwoUnits()
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 2);
            MoveOk(prep, Bench(0), Board(0, 0));
            MoveOk(prep, Bench(1), Board(5, 2));
            OwnedUnit first = prep.Roster.Get(Board(0, 0));
            OwnedUnit second = prep.Roster.Get(Board(5, 2));

            MoveOk(prep, Board(0, 0), Board(5, 2));

            Assert.That(prep.Roster.Get(Board(0, 0)), Is.SameAs(second));
            Assert.That(prep.Roster.Get(Board(5, 2)), Is.SameAs(first));
        }

        [Test]
        public void ABoardUnitCanMoveOnAFullBoard()
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 3);
            MoveOk(prep, Bench(0), Board(0, 0));
            MoveOk(prep, Bench(1), Board(1, 0));
            MoveOk(prep, Bench(2), Board(2, 0));

            MoveOk(prep, Board(0, 0), Board(4, 2));

            Assert.That(prep.Roster.Get(Board(0, 0)), Is.Null);
            Assert.That(prep.Roster.Get(Board(4, 2)), Is.Not.Null);
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(3));
        }

        [Test]
        public void ABoardUnitReturnsToTheBench()
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 1);
            MoveOk(prep, Bench(0), Board(0, 0));
            OwnedUnit unit = prep.Roster.Get(Board(0, 0));

            MoveOk(prep, Board(0, 0), Bench(7));

            Assert.That(prep.Roster.Get(Bench(7)), Is.SameAs(unit));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(0));
        }

        [Test]
        public void BenchSlotsCanBeRearrangedAndSwapped()
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 2);
            OwnedUnit first = prep.Roster.Get(Bench(0));
            OwnedUnit second = prep.Roster.Get(Bench(1));

            MoveOk(prep, Bench(0), Bench(1));

            Assert.That(prep.Roster.Get(Bench(0)), Is.SameAs(second));
            Assert.That(prep.Roster.Get(Bench(1)), Is.SameAs(first));

            MoveOk(prep, Bench(1), Bench(5));

            Assert.That(prep.Roster.Get(Bench(1)), Is.Null);
            Assert.That(prep.Roster.Get(Bench(5)), Is.SameAs(first));
        }

        [Test]
        public void DroppingAUnitOnItsOwnSlotChangesNothing()
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 1);
            OwnedUnit unit = prep.Roster.Get(Bench(0));

            MoveOk(prep, Bench(0), Bench(0));

            Assert.That(prep.Roster.Get(Bench(0)), Is.SameAs(unit));
            Assert.That(BenchCount(prep), Is.EqualTo(1));
        }

        [TestCase(0, 0)]
        [TestCase(6, 2)]
        [TestCase(3, 1)]
        public void EveryCellOfThePlayersHalfIsUsable(int column, int row)
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 1);

            Assert.That(prep.MoveUnit(Bench(0), Board(column, row)), Is.EqualTo(PrepResult.Ok));
        }

        [TestCase(7, 0)]
        [TestCase(0, 3)]
        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(5, 5)]
        public void CellsOutsideThePlayersHalfAreInvalid(int column, int row)
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 1);
            OwnedUnit unit = prep.Roster.Get(Bench(0));
            int version = prep.Version;

            Assert.That(prep.MoveUnit(Bench(0), Board(column, row)), Is.EqualTo(PrepResult.InvalidCell));
            Assert.That(prep.MoveUnit(Board(column, row), Bench(1)), Is.EqualTo(PrepResult.InvalidCell));

            Assert.That(prep.Roster.Get(Bench(0)), Is.SameAs(unit));
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [TestCase(8)]
        [TestCase(-1)]
        public void BenchSlotsOutsideTheBenchAreInvalid(int index)
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 1);

            Assert.That(prep.MoveUnit(Bench(0), Bench(index)), Is.EqualTo(PrepResult.InvalidBenchSlot));
            Assert.That(prep.MoveUnit(Bench(index), Bench(1)), Is.EqualTo(PrepResult.InvalidBenchSlot));
            Assert.That(prep.Roster.Get(Bench(0)), Is.Not.Null);
        }

        [Test]
        public void MovingFromAnEmptySlotFails()
        {
            PrepState prep = NewPrep();
            BuyDistinct(prep, 1);
            int version = prep.Version;

            Assert.That(prep.MoveUnit(Bench(3), Board(0, 0)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.MoveUnit(Board(2, 2), Bench(4)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.Version, Is.EqualTo(version));
        }
    }
}
