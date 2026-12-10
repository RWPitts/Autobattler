using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Any unit trains any unit of its class; a promotion branch passes only between units of the same kind.</summary>
    public class ClassMateTrainingTests
    {
        private static CatalogEntry Kind(PrepState prep, int rotationIndex = 0)
        {
            return new CatalogEntry(UnitId(prep, rotationIndex), 1, prep.Classes[rotationIndex]);
        }

        /// <summary>Another kind of unit in the same class as <see cref="Kind"/>.</summary>
        private static CatalogEntry ClassMate(PrepState prep, int rotationIndex = 0)
        {
            return new CatalogEntry(UnitId(prep, rotationIndex) + "Mate", 1, prep.Classes[rotationIndex]);
        }

        /// <summary>The unit to train on bench slot 0 and the copy on bench slot 1.</summary>
        private static PrepState PrepWith(PrepState prep, CatalogEntry target, int targetRank, CatalogEntry copy, int copyRank)
        {
            prep.AcquireUnit(target, targetRank, 0);
            prep.AcquireUnit(copy, copyRank, 0);
            return prep;
        }

        /// <summary>Promotes the copy in bench slot 1 and wins it enough fights on the board that training the target (one level below promotion) reaches the promotion level; returns the copy's slot.</summary>
        private static Slot PromotedCopyWithEnoughEarnedXp(PrepState prep)
        {
            prep.PromoteUnit(Bench(1), PickOption.Second);
            MoveOk(prep, Bench(1), Board(3, 0));
            int wins = UnitXp.ToNextRank(RunRules.PickLevel(PromotionPick.Branch) - 1) - RunRules.TRAIN_XP;
            for (int fight = 0; fight < wins; fight++)
            {
                prep.CompleteFight(FightOutcome.Win);
            }

            return Board(3, 0);
        }

        [Test]
        public void AClassMateOfAnotherKindTrains()
        {
            PrepState prep = NewPrep();
            PrepWith(prep, Kind(prep), 1, ClassMate(prep), 1);

            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.Ok));

            OwnedUnit trained = prep.Roster.Get(Bench(0));
            Assert.That(trained.Entry.Id, Is.EqualTo(UnitId(prep, 0)), "the target keeps its own kind");
            Assert.That(trained.Rank, Is.EqualTo(2), "5 XP is what level 1 needs");
            Assert.That(prep.Roster.Get(Bench(1)), Is.Null);
        }

        [Test]
        public void AUnitOfAnotherClassIsRefused()
        {
            PrepState prep = NewPrep();
            PrepWith(prep, Kind(prep, 0), 1, Kind(prep, 1), 1);

            Assert.That(prep.CheckTrain(Bench(1), Bench(0), out _), Is.EqualTo(PrepResult.NotSameUnit));
            Assert.That(prep.TrainUnit(Bench(1), Bench(0)), Is.EqualTo(PrepResult.NotSameUnit));
            Assert.That(prep.Roster.Get(Bench(1)), Is.Not.Null);
        }

        [Test]
        public void ABranchIsNotPassedAcrossKinds()
        {
            PrepState prep = NewPrep();
            PrepWith(prep, Kind(prep), RunRules.PickLevel(PromotionPick.Branch) - 1, ClassMate(prep), RunRules.PickLevel(PromotionPick.Branch));
            Slot copy = PromotedCopyWithEnoughEarnedXp(prep);

            prep.CheckTrain(copy, Bench(0), out TrainInfo preview);
            prep.TrainUnit(copy, Bench(0));

            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.None));
            Assert.That(preview.UnlocksPick, Is.True, "it crosses the promotion level with no branch of its own");
        }

        [Test]
        public void ABranchIsPassedWithinAKind()
        {
            PrepState prep = NewPrep();
            PrepWith(prep, Kind(prep), RunRules.PickLevel(PromotionPick.Branch) - 1, Kind(prep), RunRules.PickLevel(PromotionPick.Branch));
            Slot copy = PromotedCopyWithEnoughEarnedXp(prep);

            prep.CheckTrain(copy, Bench(0), out TrainInfo preview);
            prep.TrainUnit(copy, Bench(0));

            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.Second));
            Assert.That(preview.UnlocksPick, Is.False, "it arrives with the copy's branch");
        }

        [Test]
        public void TheRosterKnowsWhenItOwnsAClassMate()
        {
            PrepState prep = NewPrep();
            prep.AcquireUnit(Kind(prep, 0), 1, 0);

            Assert.That(prep.Roster.OwnsClassMate(Kind(prep, 0)), Is.True);
            Assert.That(prep.Roster.OwnsClassMate(ClassMate(prep, 0)), Is.True);
            Assert.That(prep.Roster.OwnsClassMate(Kind(prep, 1)), Is.False);
        }
    }
}
