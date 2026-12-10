using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>The promotion choice's logic: each branch's card text, the training preview's note, and teaching the choice once.</summary>
    public class PromotionUiTests
    {
        private const string SHIELDBEARER_PATH = "Assets/Data/Units/Temp_Shieldbearer.asset";
        private const string ID = "unit.test.name";

        private static string Key(string key)
        {
            return key;
        }

        [Test]
        public void EachCardShowsItsBranchMoveLineAndHint()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(SHIELDBEARER_PATH);
            Assert.IsNotNull(asset, "Missing " + SHIELDBEARER_PATH);

            PromotionCard first = PromotionCards.For(asset, PromotionBranch.First, RunRules.PROMOTION_RANK, Key);
            PromotionCard second = PromotionCards.For(asset, PromotionBranch.Second, RunRules.PROMOTION_RANK, Key);

            UnitDefinition firstMove = asset.ToDefinition(new MoveForm(PromotionBranch.First, false));
            Assert.AreEqual(PromotionBranch.First, first.Branch);
            Assert.AreEqual(AbilitySummary.MoveNameKey(firstMove), first.Name);
            Assert.AreEqual(AbilitySummary.Build(firstMove, RunRules.PROMOTION_RANK, Key), first.Line);
            Assert.AreEqual(asset.FirstPromotion.HintKey, first.Hint);
            Assert.AreEqual(asset.SecondPromotion.HintKey, second.Hint);
            Assert.IsNotEmpty(first.Hint);
        }

        [Test]
        public void TrainingIntoPromotionRankSaysItPromotes()
        {
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK - 1, RunRules.PROMOTION_RANK - 1);
            Slot trained = OneTrainingShortOfTheNextRank(prep);

            prep.CheckTrain(Slot.Bench(1), trained, out TrainInfo preview);

            Assert.AreEqual("promotion.ui.preview_promotes", PromotionCards.TrainNoteKey(preview));
        }

        [Test]
        public void TrainingIntoMasteryRankSaysItMasters()
        {
            PrepState prep = PrepWith(RunRules.MASTERY_RANK - 1, RunRules.PROMOTION_RANK);
            prep.PromoteUnit(Slot.Bench(0), PromotionBranch.First);
            Slot trained = OneTrainingShortOfTheNextRank(prep);

            prep.CheckTrain(Slot.Bench(1), trained, out TrainInfo preview);

            Assert.AreEqual("promotion.ui.preview_masters", PromotionCards.TrainNoteKey(preview));
        }

        [Test]
        public void OrdinaryTrainingHasNoNote()
        {
            PrepState prep = PrepWith(1, 1);

            prep.CheckTrain(Slot.Bench(1), Slot.Bench(0), out TrainInfo preview);

            Assert.IsNull(PromotionCards.TrainNoteKey(preview));
        }

        [Test]
        public void TheChoiceIsTaughtOnceWithTheFirstUnitThatMayPick()
        {
            var storage = new MemoryStorage();
            var teaching = new PromotionTeaching(storage);
            PrepState prep = PrepWith(RunRules.PROMOTION_RANK - 1, RunRules.PROMOTION_RANK);

            Assert.AreEqual(Slot.Bench(1), teaching.UnitToTeach(prep.Roster));

            teaching.MarkDone();

            Assert.IsNull(teaching.UnitToTeach(prep.Roster));
            Assert.AreEqual(1, storage.FlushCount);
            Assert.IsNull(new PromotionTeaching(storage).UnitToTeach(prep.Roster), "it stays taught");
        }

        [Test]
        public void NothingIsTaughtWhileNoUnitMayPick()
        {
            var teaching = new PromotionTeaching(new MemoryStorage());

            Assert.IsNull(teaching.UnitToTeach(PrepWith(RunRules.PROMOTION_RANK - 1).Roster));
        }

        /// <summary>A prep state with one unit of the same kind per rank given, on bench slots 0, 1, ... in order.</summary>
        private static PrepState PrepWith(params int[] ranks)
        {
            var entry = new CatalogEntry(ID, 1, UnitClass.Paladin);
            var entries = new List<CatalogEntry> { entry };
            for (int i = 1; i < RunRules.CLASS_COUNT; i++)
            {
                entries.Add(new CatalogEntry(((UnitClass)i).ToString(), 1, (UnitClass)i));
            }

            var prep = new PrepState(new UnitCatalog(entries), 1, 0);
            foreach (int rank in ranks)
            {
                prep.AcquireUnit(entry, rank, 0);
            }

            return prep;
        }

        /// <summary>
        /// Moves the first bench unit onto the board and wins fights until one training is all it needs for its next
        /// rank (a copy that joined at its rank brings no XP of its own); returns its slot.
        /// </summary>
        private static Slot OneTrainingShortOfTheNextRank(PrepState prep)
        {
            Slot board = Slot.Board(new Cell(3, 0));
            Assert.AreEqual(PrepResult.Ok, prep.MoveUnit(Slot.Bench(0), board));
            int scale = RunRules.ActXpScale(prep.Act);
            int wins = (UnitXp.ToNextRank(prep.Roster.Get(board).Rank) - RunRules.TRAIN_XP * scale) / (RunRules.WIN_UNIT_XP * scale);
            for (int fight = 0; fight < wins; fight++)
            {
                prep.CompleteFight(FightOutcome.Win);
            }

            return board;
        }

        private sealed class MemoryStorage : ISettingsStorage
        {
            private readonly Dictionary<string, int> values = new Dictionary<string, int>();

            public int FlushCount { get; private set; }

            public bool TryGetInt(string key, out int value)
            {
                return values.TryGetValue(key, out value);
            }

            public void SetInt(string key, int value)
            {
                values[key] = value;
            }

            public void Flush()
            {
                FlushCount++;
            }
        }
    }
}
