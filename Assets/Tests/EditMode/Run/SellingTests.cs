using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class SellingTests
    {
        [Test]
        public void SellingARankOneUnitRefundsItsPriceAndEmptiesTheSlot()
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

        // Price x (rank + 3) / 4, rounded down: rank 1 returns the price, rank 5 twice it, rank 9 three times it. The
        // unit has no resale cap (one trained up from a bought recruit); free units given a high rank are capped.
        [TestCase(1, 1, 1)]
        [TestCase(1, 5, 2)]
        [TestCase(1, 9, 3)]
        [TestCase(2, 3, 3)]
        [TestCase(3, 2, 3)]
        [TestCase(3, 4, 5)]
        public void ARankedUnitSellsForItsPriceScaledByRank(int price, int rank, int expectedRefund)
        {
            PrepState prep = NewPrep(price: price);
            OwnedUnit unit = new OwnedUnit(new CatalogEntry(UnitId(prep, 0), price, prep.Classes[0]), rank);

            Assert.That(unit.SellPrice, Is.EqualTo(expectedRefund));
        }

        [Test]
        public void BuyingAThirdCopyAndSellingItNeverMakesGold()
        {
            PrepState prep = NewPrep(price: 2);
            BuyUnits(prep, UnitId(prep, 0), 3);
            Assert.That(BenchCount(prep), Is.EqualTo(3), "copies are separate units, nothing merges");
            int gold = prep.Gold;

            prep.SellUnit(Bench(0));
            prep.SellUnit(Bench(1));
            prep.SellUnit(Bench(2));

            Assert.That(prep.Gold, Is.EqualTo(gold + 6));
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
