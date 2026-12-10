using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Branching promotions: picking a branch at rank 4, mastery at rank 7, branches through training, and saves.</summary>
    public class PromotionTests
    {
        private static CatalogEntry Entry(PrepState prep)
        {
            return new CatalogEntry(UnitId(prep, 0), 1, prep.Classes[0]);
        }

        /// <summary>A prep state with one unit per rank given, on bench slots 0, 1, ... in order.</summary>
        private static PrepState PrepWith(params int[] ranks)
        {
            PrepState prep = NewPrep();
            CatalogEntry entry = Entry(prep);
            foreach (int rank in ranks)
            {
                prep.AcquireUnit(entry, rank, 0);
            }

            return prep;
        }

        /// <summary>Gives the unit all but one training's XP toward its next rank (a copy that joined at its rank brings no XP of its own).</summary>
        private static void OneTrainingShortOfTheNextRank(OwnedUnit unit)
        {
            unit.AddXp(UnitXp.ToNextRank(unit.Rank) - RunRules.TRAIN_XP * RunRules.ActXpScale(RunRules.CURRENT_ACT));
        }

        [Test]
        public void AUnitAtPromotionRankPicksABranch()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK);
            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(unit.CanPromote, Is.True);

            Assert.That(prep.PromoteUnit(Bench(0), PromotionBranch.Second), Is.EqualTo(PrepResult.Ok));

            Assert.That(unit.Branch, Is.EqualTo(PromotionBranch.Second));
            Assert.That(unit.CanPromote, Is.False);
            Assert.That(unit.Form, Is.EqualTo(new MoveForm(PromotionBranch.Second, false)));
        }

        [Test]
        public void FirstPromotableIsNullWhenNoUnitMayPick()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK - 1);

            Assert.That(prep.Roster.FirstPromotable(), Is.Null);
        }

        [Test]
        public void FirstPromotableSkipsPromotedUnitsAndLooksAtTheBenchBeforeTheBoard()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK, RunRules.PROMOTION_RANK - 1, RunRules.PROMOTION_RANK, RunRules.PROMOTION_RANK);
            prep.PromoteUnit(Bench(0), PromotionBranch.First);
            MoveOk(prep, Bench(2), Board(0, 0));

            Assert.That(prep.Roster.FirstPromotable(), Is.EqualTo(Bench(3)), "the bench comes first");

            prep.PromoteUnit(Bench(3), PromotionBranch.Second);

            Assert.That(prep.Roster.FirstPromotable(), Is.EqualTo(Board(0, 0)));
        }

        [Test]
        public void AUnitBelowPromotionRankCannotPick()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK - 1);

            Assert.That(prep.Roster.Get(Bench(0)).CanPromote, Is.False);
            Assert.That(prep.PromoteUnit(Bench(0), PromotionBranch.First), Is.EqualTo(PrepResult.NotPromotable));
            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PromotionBranch.None));
        }

        [Test]
        public void APickIsForGood()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK);
            prep.PromoteUnit(Bench(0), PromotionBranch.First);

            Assert.That(prep.PromoteUnit(Bench(0), PromotionBranch.Second), Is.EqualTo(PrepResult.AlreadyPromoted));
            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PromotionBranch.First));
        }

        [Test]
        public void OnlyTheTwoBranchesCanBePicked()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK);
            int version = prep.Version;

            Assert.That(prep.CheckPromote(Bench(0), PromotionBranch.None), Is.EqualTo(PrepResult.NoSuchBranch));
            Assert.That(prep.PromoteUnit(Bench(0), (PromotionBranch)3), Is.EqualTo(PrepResult.NoSuchBranch));
            Assert.That(prep.PromoteUnit(Bench(1), PromotionBranch.First), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.Version, Is.EqualTo(version), "a refused pick changes nothing");
        }

        [Test]
        public void PromotingRaisesOnPromotedAfterOnChanged()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK);
            var events = new List<string>();
            prep.OnChanged += () => events.Add("changed");
            prep.OnPromoted += slot => events.Add("promoted " + slot.BenchIndex);

            prep.PromoteUnit(Bench(0), PromotionBranch.First);

            Assert.That(events, Is.EqualTo(new[] { "changed", "promoted 0" }));
        }

        [Test]
        public void ABranchIsMasteredAtMasteryRank()
        {
            PrepState prep = PrepWith(RunRules.MASTERY_RANK - 1, RunRules.MASTERY_RANK, RunRules.MASTERY_RANK);
            prep.PromoteUnit(Bench(0), PromotionBranch.First);
            prep.PromoteUnit(Bench(1), PromotionBranch.First);

            Assert.That(prep.Roster.Get(Bench(0)).IsMastered, Is.False);
            Assert.That(prep.Roster.Get(Bench(1)).IsMastered, Is.True);
            Assert.That(prep.Roster.Get(Bench(1)).Form, Is.EqualTo(new MoveForm(PromotionBranch.First, true)));
            Assert.That(prep.Roster.Get(Bench(2)).IsMastered, Is.False, "no branch, nothing to master");
            Assert.That(prep.Roster.Get(Bench(2)).Form, Is.EqualTo(MoveForm.Base));
        }

        [Test]
        public void TrainingKeepsTheTargetsOwnBranch()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK, RunRules.PROMOTION_RANK);
            prep.PromoteUnit(Bench(0), PromotionBranch.First);
            prep.PromoteUnit(Bench(1), PromotionBranch.Second);

            prep.TrainUnit(Bench(1), Bench(0));

            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PromotionBranch.First));
        }

        [Test]
        public void ATargetWithNoBranchTakesTheCopys()
        {
            PrepState prep = PrepWith(3, RunRules.PROMOTION_RANK);
            prep.PromoteUnit(Bench(1), PromotionBranch.Second);

            prep.CheckTrain(Bench(1), Bench(0), out TrainInfo preview);
            prep.TrainUnit(Bench(1), Bench(0));

            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PromotionBranch.Second));
            Assert.That(preview.UnlocksPromotion, Is.False, "it arrives with the copy's branch");
            Assert.That(preview.Masters, Is.False);
        }

        [Test]
        public void TrainingAcrossPromotionRankUnlocksAPick()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK - 1, RunRules.PROMOTION_RANK - 1);
            OneTrainingShortOfTheNextRank(prep.Roster.Get(Bench(0)));

            prep.CheckTrain(Bench(1), Bench(0), out TrainInfo preview);

            Assert.That(preview.RankAfter, Is.EqualTo(RunRules.PROMOTION_RANK));
            Assert.That(preview.UnlocksPromotion, Is.True);
            Assert.That(preview.Masters, Is.False);
        }

        [Test]
        public void TrainingAcrossMasteryRankMastersABranch()
        {
            PrepState prep = PrepWith(RunRules.MASTERY_RANK - 1, RunRules.PROMOTION_RANK, RunRules.MASTERY_RANK - 1, RunRules.PROMOTION_RANK);
            prep.PromoteUnit(Bench(0), PromotionBranch.First);
            OneTrainingShortOfTheNextRank(prep.Roster.Get(Bench(0)));
            OneTrainingShortOfTheNextRank(prep.Roster.Get(Bench(2)));

            prep.CheckTrain(Bench(1), Bench(0), out TrainInfo promoted);
            prep.CheckTrain(Bench(3), Bench(2), out TrainInfo unpromoted);

            Assert.That(promoted.RankAfter, Is.EqualTo(RunRules.MASTERY_RANK));
            Assert.That(promoted.Masters, Is.True);
            Assert.That(promoted.UnlocksPromotion, Is.False);
            Assert.That(unpromoted.Masters, Is.False, "no branch to master");
            Assert.That(unpromoted.UnlocksPromotion, Is.False, "it was already past the promotion level");
        }

        [Test]
        public void ABranchSurvivesASaveRoundTrip()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK, RunRules.PROMOTION_RANK);
            prep.PromoteUnit(Bench(1), PromotionBranch.Second);
            string json = JsonUtility.ToJson(prep.Save());

            PrepState restored = PrepState.Restore(UniformCatalog(), JsonUtility.FromJson<PrepSaveData>(json));

            Assert.That(restored.Roster.Get(Bench(0)).Branch, Is.EqualTo(PromotionBranch.None));
            Assert.That(restored.Roster.Get(Bench(1)).Branch, Is.EqualTo(PromotionBranch.Second));
            Assert.That(JsonUtility.ToJson(restored.Save()), Is.EqualTo(json));
        }

        [Test]
        public void ASaveFromBeforePromotionsHasNoBranches()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK);
            string json = JsonUtility.ToJson(prep.Save()).Replace(",\"branch\":0", "");
            Assert.That(json, Does.Not.Contain("branch"));

            PrepState restored = PrepState.Restore(UniformCatalog(), JsonUtility.FromJson<PrepSaveData>(json));

            Assert.That(restored.Roster.Get(Bench(0)).Branch, Is.EqualTo(PromotionBranch.None));
            Assert.That(restored.Roster.Get(Bench(0)).CanPromote, Is.True);
        }

        [Test]
        public void ASaveWithAnImpossibleBranchIsRefused()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK, RunRules.PROMOTION_RANK - 1);

            PrepSaveData unknown = prep.Save();
            unknown.units[0].branch = 3;
            PrepSaveData tooLow = prep.Save();
            System.Array.Find(tooLow.units, saved => saved.rank < RunRules.PROMOTION_RANK).branch = (int)PromotionBranch.First;

            Assert.Throws<RunSaveException>(() => PrepState.Restore(UniformCatalog(), unknown));
            Assert.Throws<RunSaveException>(() => PrepState.Restore(UniformCatalog(), tooLow));
        }
    }
}
