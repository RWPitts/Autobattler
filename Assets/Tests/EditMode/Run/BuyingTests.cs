using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class BuyingTests
    {
        [Test]
        public void BuyingPaysThePriceAndFillsTheFirstFreeBenchSlot()
        {
            PrepState prep = NewPrep(price: 2, gold: 10);

            Assert.That(prep.BuyCard(0), Is.EqualTo(PrepResult.Ok));

            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(prep.Gold, Is.EqualTo(8));
            Assert.That(unit.Entry.Price, Is.EqualTo(2));
            Assert.That(unit.Rank, Is.EqualTo(RunRules.RECRUIT_RANK));
            Assert.That(unit.SellPrice, Is.EqualTo(2));
            Assert.That(prep.Roster.Get(Bench(1)), Is.Null);
        }

        [Test]
        public void ABoughtUnitTakesTheFirstFreeSlotEvenAfterAGap()
        {
            PrepState prep = NewPrep();
            BuyUnit(prep, UnitId(prep, 0));
            BuyUnit(prep, UnitId(prep, 1));
            prep.SellUnit(Bench(0));

            BuyUnit(prep, UnitId(prep, 2));

            Assert.That(prep.Roster.Get(Bench(0)).Entry.Id, Is.EqualTo(UnitId(prep, 2)));
            Assert.That(prep.Roster.Get(Bench(1)).Entry.Id, Is.EqualTo(UnitId(prep, 1)));
        }

        [Test]
        public void BuyingIsRefusedWhenGoldIsShort()
        {
            PrepState prep = NewPrep(price: 3, gold: 2);
            int version = prep.Version;

            Assert.That(prep.BuyCard(0), Is.EqualTo(PrepResult.NotEnoughGold));

            Assert.That(prep.Gold, Is.EqualTo(2));
            Assert.That(prep.Shop.CardAt(0), Is.Not.Null);
            Assert.That(BenchCount(prep), Is.EqualTo(0));
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [Test]
        public void BuyingWithExactlyEnoughGoldWorks()
        {
            PrepState prep = NewPrep(price: 3, gold: 3);

            Assert.That(prep.BuyCard(2), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Gold, Is.EqualTo(0));
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void ANonexistentCardCannotBeBought(int card)
        {
            PrepState prep = NewPrep();

            Assert.That(prep.BuyCard(card), Is.EqualTo(PrepResult.InvalidCard));
        }

        [Test]
        public void AFullBenchBlocksBuyingANewUnit()
        {
            PrepState prep = NewPrep();
            FillBench(prep);
            int card = FindCard(prep, UnitId(prep, 2));
            int gold = prep.Gold;
            int version = prep.Version;

            Assert.That(prep.BuyCard(card), Is.EqualTo(PrepResult.BenchFull));

            Assert.That(prep.Gold, Is.EqualTo(gold));
            Assert.That(prep.Shop.CardAt(card), Is.Not.Null);
            Assert.That(BenchCount(prep), Is.EqualTo(RunRules.BENCH_SLOTS));
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [Test]
        public void AFullBenchBlocksBuyingACopyOfAnOwnedUnitToo()
        {
            PrepState prep = NewPrep();
            FillBench(prep);
            string id = UnitId(prep, 0);
            int card = FindCard(prep, id);
            int gold = prep.Gold;

            Assert.That(prep.BuyCard(card), Is.EqualTo(PrepResult.BenchFull));

            Assert.That(prep.Gold, Is.EqualTo(gold));
            Assert.That(BenchCount(prep), Is.EqualTo(RunRules.BENCH_SLOTS));
        }

        [Test]
        public void BuyingAnOwnedUnitPutsTheCopyOnTheBenchAsItsOwnUnit()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 3);

            Assert.That(BenchCount(prep), Is.EqualTo(3));
            for (int i = 0; i < 3; i++)
            {
                OwnedUnit unit = prep.Roster.Get(Bench(i));
                Assert.That(unit.Entry.Id, Is.EqualTo(id));
                Assert.That(unit.Rank, Is.EqualTo(RunRules.RECRUIT_RANK));
                Assert.That(unit.Xp, Is.EqualTo(0));
            }
        }
    }
}
