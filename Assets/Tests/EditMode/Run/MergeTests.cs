using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class MergeTests
    {
        [Test]
        public void TwoCopiesDoNotMerge()
        {
            PrepState prep = NewPrep();

            BuyUnits(prep, UnitId(prep, 0), 2);

            Assert.That(BenchCount(prep), Is.EqualTo(2));
            Assert.That(prep.Roster.Get(Bench(0)).StarLevel, Is.EqualTo(1));
            Assert.That(prep.Roster.Get(Bench(1)).StarLevel, Is.EqualTo(1));
        }

        [Test]
        public void ThreeCopiesMergeAtOnceIntoOneTwoStar()
        {
            PrepState prep = NewPrep();

            BuyUnits(prep, UnitId(prep, 0), 3);

            Assert.That(BenchCount(prep), Is.EqualTo(1));
            OwnedUnit merged = prep.Roster.Get(Bench(0));
            Assert.That(merged.StarLevel, Is.EqualTo(2));
            Assert.That(merged.Entry.Id, Is.EqualTo(UnitId(prep, 0)));
        }

        [Test]
        public void DifferentUnitsNeverMerge()
        {
            PrepState prep = NewPrep();

            BuyUnits(prep, UnitId(prep, 0), 2);
            BuyUnits(prep, UnitId(prep, 1), 2);

            Assert.That(BenchCount(prep), Is.EqualTo(4));
        }

        [Test]
        public void StarLevelsDoNotMixAndANewCopyNeedsTwoMoreOfItsOwnLevel()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 3);

            BuyUnits(prep, id, 2);

            Assert.That(BenchCount(prep), Is.EqualTo(3));

            BuyUnits(prep, id, 1);

            Assert.That(BenchCount(prep), Is.EqualTo(2));
            Assert.That(prep.Roster.Get(Bench(0)).StarLevel, Is.EqualTo(2));
            Assert.That(prep.Roster.Get(Bench(1)).StarLevel, Is.EqualTo(2));
        }

        [Test]
        public void MergesCascadeIntoAThreeStar()
        {
            PrepState prep = NewPrep();

            BuyUnits(prep, UnitId(prep, 0), 9);

            Assert.That(BenchCount(prep), Is.EqualTo(1));
            OwnedUnit merged = prep.Roster.Get(Bench(0));
            Assert.That(merged.StarLevel, Is.EqualTo(3));
            Assert.That(merged.GoldSpent, Is.EqualTo(9));
        }

        [Test]
        public void ThreeStarsDoNotMergeFurther()
        {
            PrepState prep = NewPrep();

            BuyUnits(prep, UnitId(prep, 0), 27);

            Assert.That(BenchCount(prep), Is.EqualTo(3));
            for (int slot = 0; slot < 3; slot++)
            {
                Assert.That(prep.Roster.Get(Bench(slot)).StarLevel, Is.EqualTo(3));
            }
        }

        [Test]
        public void AMergedUnitKeepsAllTheGoldSpent()
        {
            PrepState prep = NewPrep(price: 3);

            BuyUnits(prep, UnitId(prep, 0), 3);

            Assert.That(prep.Roster.Get(Bench(0)).GoldSpent, Is.EqualTo(9));
        }

        [Test]
        public void CopiesOnTheBoardAndTheBenchMergeTogether()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);
            MoveOk(prep, Bench(0), Board(2, 1));

            BuyUnits(prep, id, 1);

            Assert.That(prep.Roster.Get(Board(2, 1)).StarLevel, Is.EqualTo(2));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(1));
        }

        [Test]
        public void TheMergedUnitTakesTheBoardSpotOfTheEarliestAcquiredCopyNotTheFirstCell()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);
            MoveOk(prep, Bench(0), Board(6, 2));
            MoveOk(prep, Bench(1), Board(0, 0));

            BuyUnits(prep, id, 1);

            Assert.That(prep.Roster.Get(Board(6, 2)).StarLevel, Is.EqualTo(2));
            Assert.That(prep.Roster.Get(Board(0, 0)), Is.Null);
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(1));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
        }

        [Test]
        public void ABoardCopyBeatsAnEarlierAcquiredBenchCopy()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);
            MoveOk(prep, Bench(1), Board(3, 1));

            BuyUnits(prep, id, 1);

            Assert.That(prep.Roster.Get(Board(3, 1)).StarLevel, Is.EqualTo(2));
            Assert.That(prep.Roster.Get(Bench(0)), Is.Null);
            Assert.That(BenchCount(prep), Is.EqualTo(0));
        }

        [Test]
        public void WithNoCopyOnTheBoardTheMergedUnitTakesTheBenchSlotOfTheEarliestCopy()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);
            MoveOk(prep, Bench(0), Bench(6));

            BuyUnits(prep, id, 1);

            Assert.That(prep.Roster.Get(Bench(6)).StarLevel, Is.EqualTo(2));
            Assert.That(BenchCount(prep), Is.EqualTo(1));
        }

        [Test]
        public void ACascadeKeepsTheBoardSpotOfTheFirstTwoStar()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 3);
            MoveOk(prep, Bench(0), Board(1, 1));

            BuyUnits(prep, id, 6);

            Assert.That(prep.Roster.Get(Board(1, 1)).StarLevel, Is.EqualTo(3));
            Assert.That(prep.Roster.Get(Board(1, 1)).GoldSpent, Is.EqualTo(9));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(1));
        }

        [Test]
        public void AMergeWorksWhenTheBoardIsFull()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);
            BuyUnit(prep, UnitId(prep, 1));
            MoveOk(prep, Bench(0), Board(0, 0));
            MoveOk(prep, Bench(1), Board(1, 0));
            MoveOk(prep, Bench(2), Board(2, 0));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(prep.Party.BoardSize));

            BuyUnits(prep, id, 1);

            Assert.That(prep.Roster.Get(Board(0, 0)).StarLevel, Is.EqualTo(2));
            Assert.That(prep.Roster.Get(Board(1, 0)), Is.Null);
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(2));
        }
    }
}
