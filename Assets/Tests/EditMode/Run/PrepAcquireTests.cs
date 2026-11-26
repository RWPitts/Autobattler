using System;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>The prep state's actions for units and gold that do not come from the shop: acquiring a unit, spending gold, free XP.</summary>
    public class PrepAcquireTests
    {
        private static CatalogEntry Entry(PrepState prep, int rotationIndex, int price = 1)
        {
            return new CatalogEntry(UnitId(prep, rotationIndex), price, prep.Classes[rotationIndex]);
        }

        [Test]
        public void AFreeUnitTakesTheFirstBenchSlotAndSellsForItsPrice()
        {
            PrepState prep = NewPrep(gold: 5);
            CatalogEntry entry = Entry(prep, 0);

            Assert.That(prep.AcquireUnit(entry, 1, 0), Is.EqualTo(PrepResult.Ok));

            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(unit.Entry, Is.SameAs(entry));
            Assert.That(unit.Rank, Is.EqualTo(1));
            Assert.That(unit.Xp, Is.EqualTo(0));
            Assert.That(prep.Gold, Is.EqualTo(5));
            prep.SellUnit(Bench(0));
            Assert.That(prep.Gold, Is.EqualTo(6), "a free unit still sells for its price scaled by rank");
        }

        [Test]
        public void AFreeCaughtUpUnitSellsForItsBasePriceOnly()
        {
            PrepState prep = NewPrep(gold: 5);
            CatalogEntry entry = Entry(prep, 0, 2);

            Assert.That(prep.AcquireUnit(entry, 8, 0), Is.EqualTo(PrepResult.Ok));
            prep.SellUnit(Bench(0));

            Assert.That(prep.Gold, Is.EqualTo(7), "a free rank 8 unit of price 2 sells for 2, not 2 x 11 / 4 = 5");
        }

        [Test]
        public void APaidUnitCostsItsPriceAndSellsForLessAtItsRank()
        {
            PrepState prep = NewPrep(gold: 20);
            CatalogEntry entry = Entry(prep, 0, 2);

            Assert.That(prep.AcquireUnit(entry, 3, 6), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(14));
            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(3));
            prep.SellUnit(Bench(0));
            Assert.That(prep.Gold, Is.EqualTo(17), "a rank 3 unit of price 2 sells for 2 x 6 / 4 = 3, so buying and selling never makes gold");
        }

        [Test]
        public void AUnitThatCostsMoreThanTheGoldIsRefusedAndNothingChanges()
        {
            PrepState prep = NewPrep(gold: 3);
            int version = prep.Version;

            Assert.That(prep.AcquireUnit(Entry(prep, 0), 3, 4), Is.EqualTo(PrepResult.NotEnoughGold));

            Assert.That(prep.Gold, Is.EqualTo(3));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [Test]
        public void AUnitNeedsAFreeBenchSlotEvenWhenACopyIsOwned()
        {
            PrepState prep = NewPrep();
            FillBench(prep);
            int gold = prep.Gold;

            Assert.That(prep.AcquireUnit(Entry(prep, 2), 1, 0), Is.EqualTo(PrepResult.BenchFull));
            Assert.That(prep.AcquireUnit(Entry(prep, 0), 1, 0), Is.EqualTo(PrepResult.BenchFull), "a copy of a unit owned twice is just another unit");
            Assert.That(prep.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void AcquiringRaisesTheSameEventsAsBuying()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep, 0);
            prep.AcquireUnit(entry, 1, 0);
            int changes = 0;
            Slot? bought = null;
            prep.OnChanged += () => changes++;
            prep.OnUnitBought += slot => bought = slot;

            prep.AcquireUnit(entry, 1, 0);

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(bought, Is.EqualTo(Bench(1)), "a copy of an owned unit is its own unit on the next free slot");
        }

        [Test]
        public void AUnitJoinsAtTheRankItIsGiven()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep, 0);

            for (int i = 0; i < 3; i++)
            {
                Assert.That(prep.AcquireUnit(entry, 7, 0), Is.EqualTo(PrepResult.Ok));
            }

            Assert.That(BenchCount(prep), Is.EqualTo(3));
            for (int i = 0; i < 3; i++)
            {
                Assert.That(prep.Roster.Get(Bench(i)).Rank, Is.EqualTo(7));
            }
        }

        [Test]
        public void ANegativePriceOrAmountIsAProgrammingError()
        {
            PrepState prep = NewPrep();

            Assert.Throws<ArgumentOutOfRangeException>(() => prep.AcquireUnit(Entry(prep, 0), 1, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => prep.SpendGold(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => prep.AddXp(-1));
        }

        [Test]
        public void SpendingGoldPaysAndIsRefusedWhenThereIsNotEnough()
        {
            PrepState prep = NewPrep(gold: 5);
            int changes = 0;
            prep.OnChanged += () => changes++;

            Assert.That(prep.SpendGold(3), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Gold, Is.EqualTo(2));
            Assert.That(prep.SpendGold(3), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.Gold, Is.EqualTo(2));
            Assert.That(prep.SpendGold(2), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Gold, Is.EqualTo(0));
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void FreeXpCanLevelThePartyUpAndSaysSo()
        {
            PrepState prep = NewPrep();
            int newLevel = 0;
            prep.OnLeveledUp += level => newLevel = level;

            prep.AddXp(3);

            Assert.That(prep.Party.Level, Is.EqualTo(2));
            Assert.That(prep.Party.Xp, Is.EqualTo(1));
            Assert.That(newLevel, Is.EqualTo(2));
        }

        [Test]
        public void FreeXpIsLostAtTheMaximumLevel()
        {
            PrepState prep = NewPrep();
            prep.AddXp(1000);

            prep.AddXp(4);

            Assert.That(prep.Party.Level, Is.EqualTo(RunRules.MAX_PARTY_LEVEL));
            Assert.That(prep.Party.Xp, Is.EqualTo(0));
        }
    }
}
