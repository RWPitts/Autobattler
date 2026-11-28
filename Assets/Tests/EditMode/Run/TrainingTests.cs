using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Ranks, XP and training: buying a copy of an owned unit, training a unit with it, and the XP units earn in fights.</summary>
    public class TrainingTests
    {
        private static CatalogEntry Entry(PrepState prep, int rotationIndex = 0, int price = 1)
        {
            return new CatalogEntry(UnitId(prep, rotationIndex), price, prep.Classes[rotationIndex]);
        }

        /// <summary>Two units of the same kind on the bench: slot 0 (the one to train) and slot 1 (the copy).</summary>
        private static PrepState PrepWithTwo(int targetRank = 1, int copyRank = 1)
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep);
            prep.AcquireUnit(entry, targetRank, 0);
            prep.AcquireUnit(entry, copyRank, 0);
            return prep;
        }

        [Test]
        public void TrainingGivesTheTargetTheTrainingXpAndUsesUpTheCopy()
        {
            PrepState prep = PrepWithTwo();

            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.Ok));

            OwnedUnit target = prep.Roster.Get(Bench(0));
            Assert.That(target.Rank, Is.EqualTo(2), "4 XP is what rank 1 needs");
            Assert.That(target.Xp, Is.EqualTo(0));
            Assert.That(prep.Roster.Get(Bench(1)), Is.Null);
        }

        [Test]
        public void OverflowCarriesIntoTheNextRank()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep);
            for (int i = 0; i < 4; i++)
            {
                prep.AcquireUnit(entry, 1, 0);
            }

            prep.TrainUnit(Bench(1), Bench(0));
            prep.TrainUnit(Bench(2), Bench(0));
            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(2));
            Assert.That(prep.Roster.Get(Bench(0)).Xp, Is.EqualTo(4), "4 XP into a rank that needs 7");

            prep.TrainUnit(Bench(3), Bench(0));

            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(3), "12 XP in all: 4 + 7 = 11 reaches rank 3");
            Assert.That(prep.Roster.Get(Bench(0)).Xp, Is.EqualTo(1));
        }

        [Test]
        public void ACopyHandsOverTheXpItEarned()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep);
            prep.AcquireUnit(entry, 1, 0);
            prep.AcquireUnit(entry, 1, 0);
            MoveOk(prep, Bench(1), Board(3, 0));
            prep.CompleteFight(FightOutcome.Win);
            Assert.That(prep.Roster.Get(Board(3, 0)).Xp, Is.EqualTo(3));

            Assert.That(prep.TrainUnit(Board(3, 0), Bench(0)), Is.EqualTo(PrepResult.Ok));

            OwnedUnit target = prep.Roster.Get(Bench(0));
            Assert.That(target.Rank, Is.EqualTo(2), "4 + 3 = 7 XP: rank 2 at 4, with 3 over");
            Assert.That(target.Xp, Is.EqualTo(3));
            Assert.That(prep.Roster.Get(Board(3, 0)), Is.Null);
        }

        [Test]
        public void ARankedCopyHandsOverEverythingItStandsFor()
        {
            PrepState prep = PrepWithTwo(targetRank: 1, copyRank: 3);

            prep.TrainUnit(Bench(1), Bench(0));

            // A rank 3 copy is worth the 11 XP it took to reach rank 3, plus the 4 of training: 15 XP, which is rank 3 (11) with 4 over.
            OwnedUnit target = prep.Roster.Get(Bench(0));
            Assert.That(target.Rank, Is.EqualTo(3));
            Assert.That(target.Xp, Is.EqualTo(4));
        }

        [Test]
        public void TheXpToTheNextRankFollowsTheTable()
        {
            int[] expected = { 4, 7, 10, 13, 16, 19, 22, 25, 0 };
            for (int rank = 1; rank <= 9; rank++)
            {
                Assert.That(UnitXp.ToNextRank(rank), Is.EqualTo(expected[rank - 1]), "rank " + rank);
            }

            Assert.That(UnitXp.ToReachRank(9), Is.EqualTo(116));
        }

        [Test]
        public void XpAtTheMaximumRankIsNotKept()
        {
            (int rank, int xp) = UnitXp.Advance(8, 20, 100);

            Assert.That(rank, Is.EqualTo(9));
            Assert.That(xp, Is.EqualTo(0));
        }

        [Test]
        public void RankFollowsTheTotalXp()
        {
            Assert.That(UnitXp.RankFor(0), Is.EqualTo(1));
            Assert.That(UnitXp.RankFor(3), Is.EqualTo(1));
            Assert.That(UnitXp.RankFor(4), Is.EqualTo(2));
            Assert.That(UnitXp.RankFor(10), Is.EqualTo(2));
            Assert.That(UnitXp.RankFor(11), Is.EqualTo(3));
            Assert.That(UnitXp.RankFor(116), Is.EqualTo(9));
            Assert.That(UnitXp.RankFor(500), Is.EqualTo(9));
        }

        [Test]
        public void TrainingNeedsTwoUnitsOfTheSameClassInDifferentSlots()
        {
            PrepState prep = NewPrep();
            prep.AcquireUnit(Entry(prep, 0), 1, 0);
            prep.AcquireUnit(Entry(prep, 1), 1, 0);
            int version = prep.Version;

            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.NotSameUnit));
            Assert.That(prep.TrainUnit(Bench(0), Bench(0)), Is.EqualTo(PrepResult.NotSameUnit));

            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(1));
            Assert.That(prep.Roster.Get(Bench(1)), Is.Not.Null);
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [Test]
        public void TrainingWithAnEmptyOrMissingSlotIsRefused()
        {
            PrepState prep = PrepWithTwo();

            Assert.That(prep.TrainUnit(Bench(5), Bench(0)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.TrainUnit(Bench(1), Bench(5)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.TrainUnit(Bench(1), Bench(8)), Is.EqualTo(PrepResult.InvalidBenchSlot));
            Assert.That(prep.TrainUnit(Board(0, 3), Bench(0)), Is.EqualTo(PrepResult.InvalidCell));
        }

        [Test]
        public void AUnitAtTheMaximumRankCannotBeTrained()
        {
            PrepState prep = PrepWithTwo(targetRank: 9);

            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.MaxRank));
            Assert.That(prep.Roster.Get(Bench(1)), Is.Not.Null, "the copy is not used up");
        }

        [Test]
        public void CheckTrainSaysWhatTrainingWouldDoAndChangesNothing()
        {
            PrepState prep = PrepWithTwo(copyRank: 2);
            int version = prep.Version;

            PrepResult result = prep.CheckTrain(Bench(1), Bench(0), out TrainInfo preview);

            Assert.That(result, Is.EqualTo(PrepResult.Ok));
            Assert.That(preview.XpGained, Is.EqualTo(RunRules.TRAIN_XP + 4), "4 for training plus the 4 XP of a rank 2 copy");
            Assert.That(preview.RankBefore, Is.EqualTo(1));
            Assert.That(preview.RankAfter, Is.EqualTo(2));
            Assert.That(preview.RankedUp, Is.True);
            Assert.That(prep.Version, Is.EqualTo(version));
            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(1));
            Assert.That(prep.CheckTrain(Bench(0), Bench(0), out _), Is.EqualTo(PrepResult.NotSameUnit));
        }

        [Test]
        public void TrainingRaisesOnChangedAndOnTrainedWithWhatHappened()
        {
            PrepState prep = PrepWithTwo();
            int changes = 0;
            TrainInfo? trained = null;
            prep.OnChanged += () => changes++;
            prep.OnTrained += info => trained = info;

            prep.TrainUnit(Bench(1), Bench(0));

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(trained.Value.Copy, Is.EqualTo(Bench(1)));
            Assert.That(trained.Value.Target, Is.EqualTo(Bench(0)));
            Assert.That(trained.Value.XpGained, Is.EqualTo(RunRules.TRAIN_XP));
            Assert.That(trained.Value.RankAfter, Is.EqualTo(2));
        }

        [Test]
        public void ARefusedTrainingRaisesNothing()
        {
            PrepState prep = PrepWithTwo(targetRank: 9);
            bool raised = false;
            prep.OnTrained += _ => raised = true;

            prep.TrainUnit(Bench(1), Bench(0));

            Assert.That(raised, Is.False);
        }

        [Test]
        public void TrainingWorksBetweenTheBoardAndTheBench()
        {
            PrepState prep = PrepWithTwo();
            MoveOk(prep, Bench(0), Board(3, 0));

            Assert.That(prep.TrainUnit(Bench(1), Board(3, 0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Roster.Get(Board(3, 0)).Rank, Is.EqualTo(2));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(1));
        }

        [Test]
        public void ATrainedUnitSellsForMoreAndTheCopiesAreGone()
        {
            PrepState prep = NewPrep(price: 3);
            CatalogEntry entry = Entry(prep, 0, 3);
            for (int i = 0; i < 4; i++)
            {
                prep.AcquireUnit(entry, 1, 0);
            }

            for (int copy = 1; copy <= 3; copy++)
            {
                prep.TrainUnit(Bench(copy), Bench(0));
            }

            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(3), "12 XP");
            int gold = prep.Gold;

            prep.SellUnit(Bench(0));

            Assert.That(prep.Gold, Is.EqualTo(gold + 4), "rank 3 of price 3: 3 x 6 / 4 = 4.5, rounded down");
            Assert.That(BenchCount(prep), Is.EqualTo(0));
        }

        [Test]
        public void TrainingWithACappedCopyNeverLowersTheTargetsSellPrice()
        {
            PrepState prep = NewPrep(gold: 20, price: 3);
            CatalogEntry entry = Entry(prep, 0, 3);
            prep.AcquireUnit(entry, 1, 0);
            prep.Roster.Get(Bench(0)).AddXp(UnitXp.ToReachRank(SimulationRules.MAX_RANK - 1));
            prep.AcquireUnit(entry, 3, 3);
            int sellPrice = prep.Roster.Get(Bench(0)).SellPrice;

            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Roster.Get(Bench(0)).SellPrice, Is.EqualTo(sellPrice), "rank 8 of price 3 sells for 8, more than the two capped values 3 + 3");
        }

        [Test]
        public void TheRosterKnowsWhichClassesAreOwned()
        {
            PrepState prep = NewPrep();
            CatalogEntry owned = Entry(prep, 0);
            prep.AcquireUnit(owned, 1, 0);

            Assert.That(prep.Roster.OwnsClassMate(owned), Is.True);
            Assert.That(prep.Roster.OwnsClassMate(Entry(prep, 1)), Is.False);
        }

        [Test]
        public void EveryUnitOnTheBoardGetsTwoXpFromAFightAndOneMoreForAWin()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep);
            prep.AcquireUnit(entry, 1, 0);
            prep.AcquireUnit(entry, 1, 0);
            MoveOk(prep, Bench(0), Board(3, 0));

            prep.CompleteFight(FightOutcome.Loss);
            Assert.That(prep.Roster.Get(Board(3, 0)).Xp, Is.EqualTo(2));
            prep.CompleteFight(FightOutcome.Draw);
            Assert.That(prep.Roster.Get(Board(3, 0)).Rank, Is.EqualTo(2), "4 XP in all reaches rank 2");
            Assert.That(prep.Roster.Get(Board(3, 0)).Xp, Is.EqualTo(0));
            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Roster.Get(Board(3, 0)).Xp, Is.EqualTo(3));
            Assert.That(prep.Roster.Get(Bench(1)).Xp, Is.EqualTo(0), "a unit on the bench earns nothing");
        }

        [Test]
        public void AFightGivesPartyXpAndUnitXpSeparately()
        {
            PrepState prep = NewPrep();
            prep.AcquireUnit(Entry(prep), 1, 0);
            MoveOk(prep, Bench(0), Board(3, 0));
            int partyXp = prep.Party.Xp;

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Party.Level, Is.EqualTo(2), "the party still gets its 2 XP, which is a level at the start");
            Assert.That(prep.Party.Xp, Is.EqualTo(partyXp));
            Assert.That(prep.Roster.Get(Board(3, 0)).Xp, Is.EqualTo(3));
        }

        [Test]
        public void ARankUpFromAFightIsReportedWithTheSlotAndTheNewRank()
        {
            PrepState prep = NewPrep();
            prep.AcquireUnit(Entry(prep), 1, 0);
            MoveOk(prep, Bench(0), Board(3, 0));
            prep.CompleteFight(FightOutcome.Draw);
            var reports = new System.Collections.Generic.List<(Slot, int)>();
            prep.OnRankedUp += (slot, rank) => reports.Add((slot, rank));

            prep.CompleteFight(FightOutcome.Draw);

            Assert.That(reports, Is.EqualTo(new[] { (Board(3, 0), 2) }));
        }

        [Test]
        public void ANoRankUpFightReportsNothing()
        {
            PrepState prep = NewPrep();
            prep.AcquireUnit(Entry(prep), 1, 0);
            MoveOk(prep, Bench(0), Board(3, 0));
            bool raised = false;
            prep.OnRankedUp += (_, _) => raised = true;

            prep.CompleteFight(FightOutcome.Loss);

            Assert.That(raised, Is.False);
        }
    }
}
