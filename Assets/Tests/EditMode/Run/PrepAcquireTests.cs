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
        public void AFreeUnitTakesTheFirstBenchSlotAndIsWorthNothingWhenSold()
        {
            PrepState prep = NewPrep(gold: 5);
            CatalogEntry entry = Entry(prep, 0);

            Assert.That(prep.AcquireUnit(entry, 1, 0), Is.EqualTo(PrepResult.Ok));

            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(unit.Entry, Is.SameAs(entry));
            Assert.That(unit.StarLevel, Is.EqualTo(1));
            Assert.That(unit.GoldSpent, Is.EqualTo(0));
            Assert.That(prep.Gold, Is.EqualTo(5));
            prep.SellUnit(Bench(0));
            Assert.That(prep.Gold, Is.EqualTo(5));
        }

        [Test]
        public void APaidUnitCostsItsPriceAndSellsForIt()
        {
            PrepState prep = NewPrep(gold: 20);
            CatalogEntry entry = Entry(prep, 0, 2);

            Assert.That(prep.AcquireUnit(entry, 2, 6), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(14));
            Assert.That(prep.Roster.Get(Bench(0)).StarLevel, Is.EqualTo(2));
            prep.SellUnit(Bench(0));
            Assert.That(prep.Gold, Is.EqualTo(20));
        }

        [Test]
        public void AUnitThatCostsMoreThanTheGoldIsRefusedAndNothingChanges()
        {
            PrepState prep = NewPrep(gold: 3);
            int version = prep.Version;

            Assert.That(prep.AcquireUnit(Entry(prep, 0), 2, 4), Is.EqualTo(PrepResult.NotEnoughGold));

            Assert.That(prep.Gold, Is.EqualTo(3));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [Test]
        public void AUnitNeedsABenchSlotUnlessItCompletesAMerge()
        {
            PrepState prep = NewPrep();
            FillBench(prep);
            int gold = prep.Gold;

            Assert.That(prep.AcquireUnit(Entry(prep, 2), 1, 0), Is.EqualTo(PrepResult.BenchFull));
            Assert.That(prep.Gold, Is.EqualTo(gold));

            Assert.That(prep.AcquireUnit(Entry(prep, 0), 1, 0), Is.EqualTo(PrepResult.Ok), "the third copy of a unit owned twice merges");
            Assert.That(prep.Roster.Get(Bench(0)).StarLevel, Is.EqualTo(2));
        }

        [Test]
        public void AcquiringRaisesTheSameEventsAsBuying()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep, 0);
            prep.AcquireUnit(entry, 1, 0);
            prep.AcquireUnit(entry, 1, 0);
            int changes = 0;
            Slot? bought = null;
            MergeInfo? merge = null;
            prep.OnChanged += () => changes++;
            prep.OnUnitBought += slot => bought = slot;
            prep.OnMerged += info => merge = info;

            prep.AcquireUnit(entry, 1, 0);

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(bought, Is.Null, "it merged at once");
            Assert.That(merge.Value.StarLevel, Is.EqualTo(2));

            prep.AcquireUnit(Entry(prep, 1), 1, 0);
            Assert.That(bought, Is.EqualTo(Bench(1)));
        }

        [Test]
        public void TheMergePreviewTakesAStarLevel()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep, 0);
            prep.AcquireUnit(entry, 2, 0);
            prep.AcquireUnit(entry, 2, 0);

            Assert.That(prep.MergeStarIfAdded(entry, 2), Is.EqualTo(3));
            Assert.That(prep.MergeStarIfAdded(entry, 1), Is.EqualTo(0));
            Assert.That(prep.MergeStarIfAdded(entry, 3), Is.EqualTo(0), "a 3 star never merges");
        }

        [Test]
        public void ThreeStarUnitsNeverMergeSoAFourStarCannotExist()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep, 0);

            for (int i = 0; i < 3; i++)
            {
                Assert.That(prep.AcquireUnit(entry, 3, 0), Is.EqualTo(PrepResult.Ok));
            }

            Assert.That(BenchCount(prep), Is.EqualTo(3));
            for (int i = 0; i < 3; i++)
            {
                Assert.That(prep.Roster.Get(Bench(i)).StarLevel, Is.EqualTo(3));
            }
        }

        [Test]
        public void ABenchFullOfThreeStarsCannotTakeAnotherOne()
        {
            PrepState prep = NewPrep();
            FillBench(prep);
            foreach (int slot in new[] { 0, 1 })
            {
                prep.SellUnit(Bench(slot));
            }

            CatalogEntry entry = Entry(prep, 2);
            prep.AcquireUnit(entry, 3, 0);
            prep.AcquireUnit(entry, 3, 0);
            Assert.That(prep.AcquireUnit(entry, 3, 0), Is.EqualTo(PrepResult.BenchFull));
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

        [Test]
        public void TheRosterAsksForRoomPerStarLevel()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep, 0);
            prep.AcquireUnit(entry, 2, 0);
            prep.AcquireUnit(entry, 2, 0);
            for (int rotationIndex = 1; rotationIndex <= 5; rotationIndex++)
            {
                prep.AcquireUnit(Entry(prep, rotationIndex), 1, 0);
            }

            prep.AcquireUnit(Entry(prep, 1), 1, 0);

            Assert.That(prep.Roster.HasFreeBenchSlot, Is.False);
            Assert.That(prep.Roster.CanAdd(entry, 2), Is.True, "a third 2 star merges");
            Assert.That(prep.Roster.CanAdd(entry, 3), Is.False, "a 3 star has nothing to merge with");
            Assert.That(prep.Roster.CanAdd(entry, 1), Is.False, "no 1 star copies to merge with");
        }
    }
}
