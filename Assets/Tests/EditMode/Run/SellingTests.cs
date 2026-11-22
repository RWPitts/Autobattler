using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class SellingTests
    {
        [Test]
        public void SellingRefundsAllTheGoldSpentAndEmptiesTheSlot()
        {
            PrepState prep = NewPrep(price: 3, gold: 10);
            prep.BuyCard(0);
            Assert.That(prep.Gold, Is.EqualTo(7));
            int version = prep.Version;

            Assert.That(prep.SellUnit(Bench(0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(10));
            Assert.That(prep.Roster.Get(Bench(0)), Is.Null);
            Assert.That(prep.Version, Is.EqualTo(version + 1));
        }

        [Test]
        public void ABoardUnitCanBeSold()
        {
            PrepState prep = NewPrep(price: 2, gold: 10);
            prep.BuyCard(0);
            MoveOk(prep, Bench(0), Board(3, 1));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(1));

            Assert.That(prep.SellUnit(Board(3, 1)), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(10));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(0));
        }

        [Test]
        public void AMergedUnitRefundsTheGoldOfEveryCopy()
        {
            PrepState prep = NewPrep(price: 2);
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 3);
            OwnedUnit twoStar = prep.Roster.Get(Bench(0));
            Assert.That(twoStar.StarLevel, Is.EqualTo(2));
            Assert.That(twoStar.GoldSpent, Is.EqualTo(6));
            int gold = prep.Gold;

            prep.SellUnit(Bench(0));

            Assert.That(prep.Gold, Is.EqualTo(gold + 6));
        }

        [Test]
        public void AThreeStarRefundsAllNineCopies()
        {
            PrepState prep = NewPrep(price: 2);
            BuyUnits(prep, UnitId(prep, 0), 9);
            OwnedUnit threeStar = prep.Roster.Get(Bench(0));
            Assert.That(threeStar.StarLevel, Is.EqualTo(3));
            Assert.That(threeStar.GoldSpent, Is.EqualTo(18));
            int gold = prep.Gold;

            prep.SellUnit(Bench(0));

            Assert.That(prep.Gold, Is.EqualTo(gold + 18));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
        }

        [Test]
        public void SellingFromAnEmptySlotFails()
        {
            PrepState prep = NewPrep(gold: 5);
            int version = prep.Version;

            Assert.That(prep.SellUnit(Bench(0)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.SellUnit(Board(0, 0)), Is.EqualTo(PrepResult.EmptySlot));

            Assert.That(prep.Gold, Is.EqualTo(5));
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [Test]
        public void SellingFromANonexistentSlotFails()
        {
            PrepState prep = NewPrep();

            Assert.That(prep.SellUnit(Bench(8)), Is.EqualTo(PrepResult.InvalidBenchSlot));
            Assert.That(prep.SellUnit(Bench(-1)), Is.EqualTo(PrepResult.InvalidBenchSlot));
            Assert.That(prep.SellUnit(Board(0, 3)), Is.EqualTo(PrepResult.InvalidCell));
            Assert.That(prep.SellUnit(Board(7, 0)), Is.EqualTo(PrepResult.InvalidCell));
        }
    }
}
