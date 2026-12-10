using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>The 3 promotion picks: the branch at level 5, its upgrade at 14 and the capstone at 20, in order and only with data; Retrain, training and saves.</summary>
    public class PromotionTests
    {
        private static readonly int BRANCH_LEVEL = RunRules.PickLevel(PromotionPick.Branch);
        private static readonly int UPGRADE_LEVEL = RunRules.PickLevel(PromotionPick.Upgrade);
        private static readonly int CAPSTONE_LEVEL = RunRules.PickLevel(PromotionPick.Capstone);
        private static readonly PromotionOptions FIRST_CAPSTONE_ONLY = new PromotionOptions(false, false, true, false);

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

        /// <summary>A uniform catalog whose every unit has these promotion options.</summary>
        private static UnitCatalog CatalogWith(PromotionOptions options)
        {
            var entries = new List<CatalogEntry>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                var unitClass = (UnitClass)i;
                entries.Add(new CatalogEntry(unitClass.ToString(), 1, unitClass, options));
            }

            return new UnitCatalog(entries);
        }

        /// <summary>Like <see cref="PrepWith"/>, with units that have these promotion options.</summary>
        private static PrepState PrepWithOptions(PromotionOptions options, params int[] ranks)
        {
            UnitCatalog catalog = CatalogWith(options);
            var prep = new PrepState(catalog, 1, RICH);
            CatalogEntry entry = catalog.Find(UnitId(prep, 0));
            foreach (int rank in ranks)
            {
                prep.AcquireUnit(entry, rank, 0);
            }

            return prep;
        }

        /// <summary>Picks the unit's branch (<paramref name="branch"/>) and the first upgrade of it.</summary>
        private static void PromoteBranchAndUpgrade(PrepState prep, Slot slot, PickOption branch = PickOption.First)
        {
            Assert.That(prep.PromoteUnit(slot, branch), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.PromoteUnit(slot, PickOption.First), Is.EqualTo(PrepResult.Ok));
        }

        /// <summary>Gives the unit all but one training's XP toward its next rank (a copy that joined at its rank brings no XP of its own).</summary>
        private static void OneTrainingShortOfTheNextRank(OwnedUnit unit)
        {
            unit.AddXp(UnitXp.ToNextRank(unit.Rank) - RunRules.TRAIN_XP * RunRules.ActXpScale(RunRules.CURRENT_ACT));
        }

        [Test]
        public void AUnitAtPromotionRankPicksABranch()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch));
            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(unit.CanPromote, Is.True);

            Assert.That(prep.PromoteUnit(Bench(0), PickOption.Second), Is.EqualTo(PrepResult.Ok));

            Assert.That(unit.Branch, Is.EqualTo(PickOption.Second));
            Assert.That(unit.CanPromote, Is.False);
            Assert.That(unit.Form, Is.EqualTo(new MoveForm(PickOption.Second)));
        }

        [Test]
        public void FirstPromotableIsNullWhenNoUnitMayPick()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch) - 1);

            Assert.That(prep.Roster.FirstPromotable(), Is.Null);
        }

        [Test]
        public void FirstPromotableSkipsPromotedUnitsAndLooksAtTheBenchBeforeTheBoard()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch), RunRules.PickLevel(PromotionPick.Branch) - 1, RunRules.PickLevel(PromotionPick.Branch), RunRules.PickLevel(PromotionPick.Branch));
            prep.PromoteUnit(Bench(0), PickOption.First);
            MoveOk(prep, Bench(2), Board(0, 0));

            Assert.That(prep.Roster.FirstPromotable(), Is.EqualTo(Bench(3)), "the bench comes first");

            prep.PromoteUnit(Bench(3), PickOption.Second);

            Assert.That(prep.Roster.FirstPromotable(), Is.EqualTo(Board(0, 0)));
        }

        [Test]
        public void AUnitBelowPromotionRankCannotPick()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch) - 1);

            Assert.That(prep.Roster.Get(Bench(0)).CanPromote, Is.False);
            Assert.That(prep.PromoteUnit(Bench(0), PickOption.First), Is.EqualTo(PrepResult.NotPromotable));
            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.None));
        }

        [Test]
        public void APickIsForGood()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch));
            prep.PromoteUnit(Bench(0), PickOption.First);

            Assert.That(prep.PromoteUnit(Bench(0), PickOption.Second), Is.EqualTo(PrepResult.AlreadyPromoted));
            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.First));
        }

        [Test]
        public void OnlyTheTwoBranchesCanBePicked()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch));
            int version = prep.Version;

            Assert.That(prep.CheckPromote(Bench(0), PickOption.None), Is.EqualTo(PrepResult.NoSuchOption));
            Assert.That(prep.PromoteUnit(Bench(0), (PickOption)3), Is.EqualTo(PrepResult.NoSuchOption));
            Assert.That(prep.PromoteUnit(Bench(1), PickOption.First), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.Version, Is.EqualTo(version), "a refused pick changes nothing");
        }

        [Test]
        public void PromotingRaisesOnPromotedAfterOnChanged()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch));
            var events = new List<string>();
            prep.OnChanged += () => events.Add("changed");
            prep.OnPromoted += slot => events.Add("promoted " + slot.BenchIndex);

            prep.PromoteUnit(Bench(0), PickOption.First);

            Assert.That(events, Is.EqualTo(new[] { "changed", "promoted 0" }));
        }

        [Test]
        public void PicksGoInOrderTheBranchThenItsUpgrade()
        {
            PrepState prep = PrepWith(UPGRADE_LEVEL);
            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(unit.NextPick, Is.EqualTo(PromotionPick.Branch), "the branch comes first, even past the upgrade level");

            Assert.That(prep.PromoteUnit(Bench(0), PickOption.Second), Is.EqualTo(PrepResult.Ok));
            Assert.That(unit.NextPick, Is.EqualTo(PromotionPick.Upgrade));

            Assert.That(prep.PromoteUnit(Bench(0), PickOption.First), Is.EqualTo(PrepResult.Ok));
            Assert.That(unit.Picks, Is.EqualTo(new UnitPicks(PickOption.Second, PickOption.First)));
            Assert.That(unit.Form, Is.EqualTo(new MoveForm(PickOption.Second, PickOption.First)));
            Assert.That(unit.CanPromote, Is.False);
            Assert.That(prep.PromoteUnit(Bench(0), PickOption.First), Is.EqualTo(PrepResult.AlreadyPromoted));
        }

        [Test]
        public void TheUpgradePickOpensAtLevelFourteen()
        {
            PrepState prep = PrepWith(UPGRADE_LEVEL - 1, UPGRADE_LEVEL);
            prep.PromoteUnit(Bench(0), PickOption.First);
            prep.PromoteUnit(Bench(1), PickOption.First);

            Assert.That(prep.Roster.Get(Bench(0)).NextPick, Is.EqualTo(PromotionPick.None));
            Assert.That(prep.PromoteUnit(Bench(0), PickOption.First), Is.EqualTo(PrepResult.AlreadyPromoted));
            Assert.That(prep.Roster.Get(Bench(1)).NextPick, Is.EqualTo(PromotionPick.Upgrade));
            Assert.That(prep.Roster.FirstPromotable(), Is.EqualTo(Bench(1)));
        }

        [Test]
        public void WithoutASecondUpgradeTheMasteryIsTheOnlyOption()
        {
            PrepState prep = PrepWith(UPGRADE_LEVEL);
            prep.PromoteUnit(Bench(0), PickOption.First);
            int version = prep.Version;

            Assert.That(prep.PromoteUnit(Bench(0), PickOption.Second), Is.EqualTo(PrepResult.NoSuchOption));
            Assert.That(prep.Version, Is.EqualTo(version), "a refused pick changes nothing");
            Assert.That(prep.CheckPromote(Bench(0), PickOption.First), Is.EqualTo(PrepResult.Ok));
        }

        [Test]
        public void ABranchWithASecondUpgradeOffersBoth()
        {
            var options = new PromotionOptions(true, false, false, false);
            PrepState prep = PrepWithOptions(options, UPGRADE_LEVEL, UPGRADE_LEVEL);
            prep.PromoteUnit(Bench(0), PickOption.First);
            prep.PromoteUnit(Bench(1), PickOption.Second);

            Assert.That(prep.PromoteUnit(Bench(0), PickOption.Second), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Roster.Get(Bench(0)).Form, Is.EqualTo(new MoveForm(PickOption.First, PickOption.Second)));
            Assert.That(prep.CheckPromote(Bench(1), PickOption.Second), Is.EqualTo(PrepResult.NoSuchOption), "the other branch has no second upgrade");
        }

        [Test]
        public void NoCapstonePickOpensWithoutCapstoneData()
        {
            PrepState prep = PrepWith(SimulationRules.MAX_RANK);
            OwnedUnit unit = prep.Roster.Get(Bench(0));
            prep.PromoteUnit(Bench(0), PickOption.First);
            prep.PromoteUnit(Bench(0), PickOption.First);

            Assert.That(unit.NextPick, Is.EqualTo(PromotionPick.None));
            Assert.That(prep.PromoteUnit(Bench(0), PickOption.First), Is.EqualTo(PrepResult.AlreadyPromoted));
        }

        [Test]
        public void ACapstoneWithDataIsPickedAtLevelTwenty()
        {
            PrepState prep = PrepWithOptions(FIRST_CAPSTONE_ONLY, CAPSTONE_LEVEL - 1, CAPSTONE_LEVEL);
            PromoteBranchAndUpgrade(prep, Bench(0));
            PromoteBranchAndUpgrade(prep, Bench(1));
            OwnedUnit unit = prep.Roster.Get(Bench(1));

            Assert.That(prep.Roster.Get(Bench(0)).NextPick, Is.EqualTo(PromotionPick.None), "level 19 is too low");
            Assert.That(unit.NextPick, Is.EqualTo(PromotionPick.Capstone));
            Assert.That(prep.PromoteUnit(Bench(1), PickOption.Second), Is.EqualTo(PrepResult.NoSuchOption), "the second capstone has no data");
            Assert.That(prep.PromoteUnit(Bench(1), PickOption.First), Is.EqualTo(PrepResult.Ok));
            Assert.That(unit.Capstone, Is.EqualTo(PickOption.First));
            Assert.That(unit.Form, Is.EqualTo(new MoveForm(PickOption.First, PickOption.First)), "a capstone leaves the move alone");
            Assert.That(unit.CanPromote, Is.False);
        }

        [Test]
        public void DrillmasterPicksComeAtThreeTwelveAndEighteen()
        {
            PrepState prep = PrepWithOptions(FIRST_CAPSTONE_ONLY, 3, 2, 12, 11, 18, 17);
            prep.Bonuses.SetLeader(LeaderKind.Drillmaster);
            for (int i = 2; i < 6; i++)
            {
                prep.PromoteUnit(Bench(i), PickOption.First);
            }

            prep.PromoteUnit(Bench(4), PickOption.First);
            prep.PromoteUnit(Bench(5), PickOption.First);

            Assert.That(prep.Roster.Get(Bench(0)).NextPick, Is.EqualTo(PromotionPick.Branch));
            Assert.That(prep.Roster.Get(Bench(1)).NextPick, Is.EqualTo(PromotionPick.None));
            Assert.That(prep.Roster.Get(Bench(2)).NextPick, Is.EqualTo(PromotionPick.Upgrade));
            Assert.That(prep.Roster.Get(Bench(3)).NextPick, Is.EqualTo(PromotionPick.None));
            Assert.That(prep.Roster.Get(Bench(4)).NextPick, Is.EqualTo(PromotionPick.Capstone));
            Assert.That(prep.Roster.Get(Bench(5)).NextPick, Is.EqualTo(PromotionPick.None));
        }

        [Test]
        public void RetrainSwitchesTheBranchClearsTheUpgradeAndKeepsTheCapstone()
        {
            PrepState prep = PrepWithOptions(FIRST_CAPSTONE_ONLY, CAPSTONE_LEVEL);
            prep.Bonuses.AddBoon(BoonKind.Retrain);
            PromoteBranchAndUpgrade(prep, Bench(0));
            prep.PromoteUnit(Bench(0), PickOption.First);
            OwnedUnit unit = prep.Roster.Get(Bench(0));

            Assert.That(prep.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(unit.Picks, Is.EqualTo(new UnitPicks(PickOption.Second, PickOption.None, PickOption.First)));
            Assert.That(unit.NextPick, Is.EqualTo(PromotionPick.Upgrade), "the level-14 pick opens again");
            Assert.That(prep.Roster.FirstPromotable(), Is.EqualTo(Bench(0)));
            Assert.That(prep.PromoteUnit(Bench(0), PickOption.First), Is.EqualTo(PrepResult.Ok));
            Assert.That(unit.Picks, Is.EqualTo(new UnitPicks(PickOption.Second, PickOption.First, PickOption.First)));
        }

        [Test]
        public void TrainingKeepsTheTargetsOwnBranch()
        {
            PrepState prep = PrepWith(BRANCH_LEVEL, BRANCH_LEVEL);
            prep.PromoteUnit(Bench(0), PickOption.First);
            prep.PromoteUnit(Bench(1), PickOption.Second);

            prep.TrainUnit(Bench(1), Bench(0));

            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.First));
        }

        [Test]
        public void ATargetWithNoBranchTakesTheCopysPicksUpToTheLevelItReaches()
        {
            PrepState prep = PrepWith(BRANCH_LEVEL - 1, UPGRADE_LEVEL);
            PromoteBranchAndUpgrade(prep, Bench(1), PickOption.Second);
            OneTrainingShortOfTheNextRank(prep.Roster.Get(Bench(0)));

            prep.CheckTrain(Bench(1), Bench(0), out TrainInfo preview);
            prep.TrainUnit(Bench(1), Bench(0));

            OwnedUnit trained = prep.Roster.Get(Bench(0));
            Assert.That(trained.Rank, Is.EqualTo(BRANCH_LEVEL));
            Assert.That(trained.Picks, Is.EqualTo(new UnitPicks(PickOption.Second)), "the branch, not the level-14 upgrade");
            Assert.That(preview.UnlocksPick, Is.False, "it arrives with the copy's branch");
        }

        [Test]
        public void ATargetBelowTheBranchLevelTakesNoPicks()
        {
            PrepState prep = PrepWith(3, BRANCH_LEVEL);
            prep.PromoteUnit(Bench(1), PickOption.Second);

            prep.TrainUnit(Bench(1), Bench(0));

            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.LessThan(BRANCH_LEVEL));
            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.None));
        }

        [Test]
        public void TrainingAcrossTheBranchLevelUnlocksAPick()
        {
            PrepState prep = PrepWith(BRANCH_LEVEL - 1, BRANCH_LEVEL - 1);
            OneTrainingShortOfTheNextRank(prep.Roster.Get(Bench(0)));

            prep.CheckTrain(Bench(1), Bench(0), out TrainInfo preview);

            Assert.That(preview.RankAfter, Is.EqualTo(BRANCH_LEVEL));
            Assert.That(preview.UnlocksPick, Is.True);
        }

        [Test]
        public void TrainingAcrossTheUpgradeLevelUnlocksThePickOnlyWithABranch()
        {
            PrepState prep = PrepWith(UPGRADE_LEVEL - 1, BRANCH_LEVEL, UPGRADE_LEVEL - 1, BRANCH_LEVEL);
            prep.PromoteUnit(Bench(0), PickOption.First);
            OneTrainingShortOfTheNextRank(prep.Roster.Get(Bench(0)));
            OneTrainingShortOfTheNextRank(prep.Roster.Get(Bench(2)));

            prep.CheckTrain(Bench(1), Bench(0), out TrainInfo promoted);
            prep.CheckTrain(Bench(3), Bench(2), out TrainInfo unpromoted);

            Assert.That(promoted.RankAfter, Is.EqualTo(UPGRADE_LEVEL));
            Assert.That(promoted.UnlocksPick, Is.True);
            Assert.That(unpromoted.UnlocksPick, Is.False, "its open pick is the branch, whose level it was already past");
        }

        [Test]
        public void TrainingAcrossTheCapstoneLevelUnlocksThePickOnlyWithData()
        {
            PrepState withData = PrepWithOptions(FIRST_CAPSTONE_ONLY, CAPSTONE_LEVEL - 1, BRANCH_LEVEL);
            PrepState without = PrepWith(CAPSTONE_LEVEL - 1, BRANCH_LEVEL);
            foreach (PrepState prep in new[] { withData, without })
            {
                PromoteBranchAndUpgrade(prep, Bench(0));
                OneTrainingShortOfTheNextRank(prep.Roster.Get(Bench(0)));
            }

            withData.CheckTrain(Bench(1), Bench(0), out TrainInfo capstone);
            without.CheckTrain(Bench(1), Bench(0), out TrainInfo none);

            Assert.That(capstone.RankAfter, Is.EqualTo(CAPSTONE_LEVEL));
            Assert.That(capstone.UnlocksPick, Is.True);
            Assert.That(none.UnlocksPick, Is.False);
        }

        [Test]
        public void ABranchSurvivesASaveRoundTrip()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch), RunRules.PickLevel(PromotionPick.Branch));
            prep.PromoteUnit(Bench(1), PickOption.Second);
            string json = JsonUtility.ToJson(prep.Save());

            PrepState restored = PrepState.Restore(UniformCatalog(), JsonUtility.FromJson<PrepSaveData>(json));

            Assert.That(restored.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.None));
            Assert.That(restored.Roster.Get(Bench(1)).Branch, Is.EqualTo(PickOption.Second));
            Assert.That(JsonUtility.ToJson(restored.Save()), Is.EqualTo(json));
        }

        [Test]
        public void ASaveFromBeforePromotionsHasNoBranches()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch));
            string json = JsonUtility.ToJson(prep.Save()).Replace(",\"branch\":0", "");
            Assert.That(json, Does.Not.Contain("branch"));

            PrepState restored = PrepState.Restore(UniformCatalog(), JsonUtility.FromJson<PrepSaveData>(json));

            Assert.That(restored.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.None));
            Assert.That(restored.Roster.Get(Bench(0)).CanPromote, Is.True);
        }

        [Test]
        public void ASaveWithAnImpossibleBranchIsRefused()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch), RunRules.PickLevel(PromotionPick.Branch) - 1);

            PrepSaveData unknown = prep.Save();
            unknown.units[0].branch = 3;
            PrepSaveData tooLow = prep.Save();
            System.Array.Find(tooLow.units, saved => saved.rank < RunRules.PickLevel(PromotionPick.Branch)).branch = (int)PickOption.First;

            Assert.Throws<RunSaveException>(() => PrepState.Restore(UniformCatalog(), unknown));
            Assert.Throws<RunSaveException>(() => PrepState.Restore(UniformCatalog(), tooLow));
        }

        [Test]
        public void AllThreePicksSurviveASaveRoundTrip()
        {
            PrepState prep = PrepWithOptions(FIRST_CAPSTONE_ONLY, CAPSTONE_LEVEL, CAPSTONE_LEVEL);
            prep.Bonuses.AddBoon(BoonKind.Retrain);
            for (int i = 0; i < 2; i++)
            {
                PromoteBranchAndUpgrade(prep, Bench(i), PickOption.Second);
                prep.PromoteUnit(Bench(i), PickOption.First);
            }

            prep.RetrainUnit(Bench(1));
            string json = JsonUtility.ToJson(prep.Save());

            PrepState restored = PrepState.Restore(CatalogWith(FIRST_CAPSTONE_ONLY), JsonUtility.FromJson<PrepSaveData>(json));

            Assert.That(restored.Roster.Get(Bench(0)).Picks, Is.EqualTo(new UnitPicks(PickOption.Second, PickOption.First, PickOption.First)));
            Assert.That(restored.Roster.Get(Bench(1)).Picks, Is.EqualTo(new UnitPicks(PickOption.First, PickOption.None, PickOption.First)), "a retrained unit keeps its capstone without an upgrade");
            Assert.That(JsonUtility.ToJson(restored.Save()), Is.EqualTo(json));
        }

        [Test]
        public void ASaveWithAnImpossibleUpgradeOrCapstoneIsRefused()
        {
            PrepState prep = PrepWith(UPGRADE_LEVEL - 1, CAPSTONE_LEVEL - 1, SimulationRules.MAX_RANK);
            for (int i = 0; i < 3; i++)
            {
                prep.PromoteUnit(Bench(i), PickOption.First);
            }

            PrepSaveData upgradeTooLow = prep.Save();
            UnitAt(upgradeTooLow, UPGRADE_LEVEL - 1).upgrade = (int)PickOption.First;
            PrepSaveData capstoneTooLow = prep.Save();
            UnitAt(capstoneTooLow, CAPSTONE_LEVEL - 1).capstone = (int)PickOption.First;
            PrepSaveData unknownCapstone = prep.Save();
            UnitAt(unknownCapstone, SimulationRules.MAX_RANK).capstone = 3;
            PrepSaveData noBranch = prep.Save();
            UnitSaveData unpromoted = UnitAt(noBranch, SimulationRules.MAX_RANK);
            unpromoted.branch = (int)PickOption.None;
            unpromoted.upgrade = (int)PickOption.First;

            Assert.DoesNotThrow(() => PrepState.Restore(UniformCatalog(), prep.Save()));
            Assert.Throws<RunSaveException>(() => PrepState.Restore(UniformCatalog(), upgradeTooLow));
            Assert.Throws<RunSaveException>(() => PrepState.Restore(UniformCatalog(), capstoneTooLow));
            Assert.Throws<RunSaveException>(() => PrepState.Restore(UniformCatalog(), unknownCapstone));
            Assert.Throws<RunSaveException>(() => PrepState.Restore(UniformCatalog(), noBranch));
        }

        private static UnitSaveData UnitAt(PrepSaveData data, int rank)
        {
            return System.Array.Find(data.units, saved => saved.rank == rank);
        }
    }
}
