using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Levels (ranks), XP and training: training a unit with a copy of its class, and the XP units earn in won fights.</summary>
    public class TrainingTests
    {
        private static CatalogEntry Entry(PrepState prep, int rotationIndex = 0, int firstAct = 1)
        {
            return new CatalogEntry(UnitId(prep, rotationIndex), firstAct, prep.Classes[rotationIndex]);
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
            Assert.That(target.Rank, Is.EqualTo(2), "5 XP is what level 1 needs");
            Assert.That(target.Xp, Is.EqualTo(0));
            Assert.That(prep.Roster.Get(Bench(1)), Is.Null);
        }

        [Test]
        public void OverflowCarriesIntoTheNextRank()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep);
            for (int i = 0; i < 5; i++)
            {
                prep.AcquireUnit(entry, 1, 0);
            }

            prep.TrainUnit(Bench(1), Bench(0));
            prep.TrainUnit(Bench(2), Bench(0));
            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(2));
            Assert.That(prep.Roster.Get(Bench(0)).Xp, Is.EqualTo(5), "5 XP into a level that needs 10");

            prep.TrainUnit(Bench(3), Bench(0));
            prep.TrainUnit(Bench(4), Bench(0));

            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(3), "20 XP in all: 5 + 10 = 15 reaches level 3");
            Assert.That(prep.Roster.Get(Bench(0)).Xp, Is.EqualTo(5));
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
            Assert.That(prep.Roster.Get(Board(3, 0)).Xp, Is.EqualTo(RunRules.WIN_UNIT_XP));

            Assert.That(prep.TrainUnit(Board(3, 0), Bench(0)), Is.EqualTo(PrepResult.Ok));

            OwnedUnit target = prep.Roster.Get(Bench(0));
            Assert.That(target.Rank, Is.EqualTo(2), "5 + 1 = 6 XP: level 2 at 5, with 1 over");
            Assert.That(target.Xp, Is.EqualTo(1));
            Assert.That(prep.Roster.Get(Board(3, 0)), Is.Null);
        }

        [Test]
        public void ACopysStartingLevelAddsNothingOnlyTheXpItEarnedSinceItJoined()
        {
            PrepState prep = PrepWithTwo(targetRank: 1, copyRank: 3);
            MoveOk(prep, Bench(1), Board(3, 0));
            prep.CompleteFight(FightOutcome.Win);
            prep.CompleteFight(FightOutcome.Win);
            OwnedUnit copy = prep.Roster.Get(Board(3, 0));
            Assert.That(copy.JoinRank, Is.EqualTo(3));
            Assert.That(copy.EarnedXp, Is.EqualTo(2 * RunRules.WIN_UNIT_XP));

            Assert.That(prep.CheckTrain(Board(3, 0), Bench(0), out TrainInfo preview), Is.EqualTo(PrepResult.Ok));

            Assert.That(preview.XpGained, Is.EqualTo(RunRules.TRAIN_XP + 2 * RunRules.WIN_UNIT_XP), "not the 15 XP it took to reach level 3");
        }

        [Test]
        public void TheXpToTheNextLevelIsFiveTimesTheLevel()
        {
            for (int rank = 1; rank < SimulationRules.MAX_RANK; rank++)
            {
                Assert.That(UnitXp.ToNextRank(rank), Is.EqualTo(5 * rank), "level " + rank);
            }

            Assert.That(UnitXp.ToNextRank(SimulationRules.MAX_RANK), Is.EqualTo(0));
            Assert.That(UnitXp.ToReachRank(3), Is.EqualTo(15));
            Assert.That(UnitXp.ToReachRank(6), Is.EqualTo(75));
            Assert.That(UnitXp.ToReachRank(10), Is.EqualTo(225));
            Assert.That(UnitXp.ToReachRank(12), Is.EqualTo(330));
        }

        [Test]
        public void XpAtTheMaximumRankIsNotKept()
        {
            (int rank, int xp) = UnitXp.Advance(26, 100, 1000);

            Assert.That(rank, Is.EqualTo(SimulationRules.MAX_RANK));
            Assert.That(xp, Is.EqualTo(0));
        }

        [Test]
        public void RankFollowsTheTotalXp()
        {
            Assert.That(UnitXp.RankFor(0), Is.EqualTo(1));
            Assert.That(UnitXp.RankFor(4), Is.EqualTo(1));
            Assert.That(UnitXp.RankFor(5), Is.EqualTo(2));
            Assert.That(UnitXp.RankFor(14), Is.EqualTo(2));
            Assert.That(UnitXp.RankFor(15), Is.EqualTo(3));
            Assert.That(UnitXp.RankFor(330), Is.EqualTo(12));
            Assert.That(UnitXp.RankFor(UnitXp.ToReachRank(SimulationRules.MAX_RANK)), Is.EqualTo(SimulationRules.MAX_RANK));
            Assert.That(UnitXp.RankFor(100000), Is.EqualTo(SimulationRules.MAX_RANK));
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
            PrepState prep = PrepWithTwo(targetRank: SimulationRules.MAX_RANK);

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
            Assert.That(preview.XpGained, Is.EqualTo(RunRules.TRAIN_XP), "a level 2 copy that earned nothing adds only the training XP");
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
            PrepState prep = PrepWithTwo(targetRank: SimulationRules.MAX_RANK);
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
        public void ATrainedUnitReleasesForNothingAndTheCopiesAreGone()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep, 0);
            for (int i = 0; i < 4; i++)
            {
                prep.AcquireUnit(entry, 1, 0);
            }

            for (int copy = 1; copy <= 3; copy++)
            {
                prep.TrainUnit(Bench(copy), Bench(0));
            }

            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(3), "15 XP");
            int gold = prep.Gold;

            prep.ReleaseUnit(Bench(0));

            Assert.That(prep.Gold, Is.EqualTo(gold));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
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
        public void OnlyAWonFightGivesXpAndOnlyToTheBoard()
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep);
            prep.AcquireUnit(entry, 1, 0);
            prep.AcquireUnit(entry, 1, 0);
            MoveOk(prep, Bench(0), Board(3, 0));

            prep.CompleteFight(FightOutcome.Loss);
            Assert.That(prep.Roster.Get(Board(3, 0)).Xp, Is.EqualTo(0), "a loss gives nothing");
            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Roster.Get(Board(3, 0)).Xp, Is.EqualTo(RunRules.WIN_UNIT_XP * RunRules.ActXpScale(prep.Act)));
            Assert.That(prep.Roster.Get(Bench(1)).Xp, Is.EqualTo(0), "a unit on the bench earns nothing");
        }

        [Test]
        public void ARankUpFromAFightIsReportedWithTheSlotAndTheNewRank()
        {
            PrepState prep = NewPrep();
            prep.AcquireUnit(Entry(prep), 1, 0);
            MoveOk(prep, Bench(0), Board(3, 0));
            for (int fight = 1; fight < UnitXp.ToNextRank(1); fight++)
            {
                prep.CompleteFight(FightOutcome.Win);
            }

            var reports = new System.Collections.Generic.List<(Slot, int)>();
            prep.OnRankedUp += (slot, _, rank) => reports.Add((slot, rank));

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(reports, Is.EqualTo(new[] { (Board(3, 0), 2) }));
        }

        [Test]
        public void ANoRankUpFightReportsNothing()
        {
            PrepState prep = NewPrep();
            prep.AcquireUnit(Entry(prep), 1, 0);
            MoveOk(prep, Bench(0), Board(3, 0));
            bool raised = false;
            prep.OnRankedUp += (_, _, _) => raised = true;

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(raised, Is.False);
        }
    }
}
