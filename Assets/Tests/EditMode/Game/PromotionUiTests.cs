using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>The promotion choice's logic: each branch, upgrade and capstone card's text, the training preview's note, and teaching the choice once.</summary>
    public class PromotionUiTests
    {
        private const string SHIELDBEARER_PATH = "Assets/Data/Units/Temp_Shieldbearer.asset";
        private const string ID = "unit.test.name";
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";

        private static string Key(string key)
        {
            return key;
        }

        [Test]
        public void EachCardShowsItsBranchMoveLineAndHint()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(SHIELDBEARER_PATH);
            Assert.IsNotNull(asset, "Missing " + SHIELDBEARER_PATH);

            PromotionCard first = PromotionCards.ForBranch(asset, PickOption.First, RunRules.PickLevel(PromotionPick.Branch), Key);
            PromotionCard second = PromotionCards.ForBranch(asset, PickOption.Second, RunRules.PickLevel(PromotionPick.Branch), Key);

            UnitDefinition firstMove = asset.ToDefinition(new MoveForm(PickOption.First));
            Assert.AreEqual(PickOption.First, first.Option);
            Assert.AreEqual(AbilitySummary.MoveNameKey(firstMove), first.Name);
            Assert.AreEqual(AbilitySummary.Build(firstMove, RunRules.PickLevel(PromotionPick.Branch), Key), first.Line);
            Assert.AreEqual(asset.FirstPromotion.HintKey, first.Hint);
            Assert.AreEqual(asset.SecondPromotion.HintKey, second.Hint);
            Assert.IsNotEmpty(first.Hint);
        }

        [Test]
        public void AnUpgradeCardShowsTheUpgradedMoveAndNoHint()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(SHIELDBEARER_PATH);
            int level = RunRules.PickLevel(PromotionPick.Upgrade);

            PromotionCard mastery = PromotionCards.ForUpgrade(asset, PickOption.Second, PickOption.First, level, Key);

            UnitDefinition upgraded = asset.ToDefinition(new MoveForm(PickOption.Second, PickOption.First));
            Assert.AreEqual(PickOption.First, mastery.Option);
            Assert.AreEqual(AbilitySummary.MoveNameKey(upgraded), mastery.Name);
            Assert.AreEqual(AbilitySummary.Build(upgraded, level, Key), mastery.Line);
            Assert.IsEmpty(mastery.Hint);
        }

        [Test]
        public void ACapstoneCardShowsItsNameAndLineFromTheCatalog()
        {
            CapstoneCatalogAsset capstones = CapstoneCatalogWith(UnitClass.Paladin, "capstone.test.name", "capstone.test.line");

            PromotionCard card = PromotionCards.ForCapstone(capstones.Get(UnitClass.Paladin, PickOption.First), PickOption.First, Key);

            Assert.AreEqual("capstone.test.name", card.Name);
            Assert.AreEqual("capstone.test.line", card.Line);
            Assert.IsEmpty(card.Hint);
            Assert.IsNull(capstones.Get(UnitClass.Paladin, PickOption.Second), "an empty capstone has no data");
            Assert.IsNull(capstones.Get(UnitClass.Rogue, PickOption.First), "a class with no entry has none");
            UnityEngine.Object.DestroyImmediate(capstones);
        }

        [Test]
        public void ARuleCardShowsTheClassRuleAndItsBaseLine()
        {
            foreach (UnitClass unitClass in System.Enum.GetValues(typeof(UnitClass)))
            {
                PromotionCard card = PromotionCards.ForRule(unitClass, Key);

                Assert.AreEqual(PickOption.None, card.Option);
                Assert.AreEqual(ClassRuleText.Title(unitClass, Key), card.Name);
                Assert.AreEqual(ClassRuleText.BaseLine(unitClass, Key), card.Line);
                Assert.IsEmpty(card.Hint);
            }
        }

        [Test]
        public void EveryCapstoneWithDataCarriesItsRuleIntoTheFight()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            Assert.IsNotNull(catalog.Capstones, "the unit catalog references the capstone catalog");

            foreach (CatalogEntry entry in catalog.BuildCatalog().Entries)
            {
                foreach (PickOption option in new[] { PickOption.First, PickOption.Second })
                {
                    bool hasData = entry.Options.Has(PromotionPick.Capstone, PickOption.First, option);
                    Assert.AreEqual(hasData, entry.Options.CapstoneOf(option).Kind != Simulation.ClassCapstone.None, entry.Id + " " + option);
                }
            }
        }

        [Test]
        public void TrainingIntoPromotionRankSaysItPromotes()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch) - 1, RunRules.PickLevel(PromotionPick.Branch) - 1);
            Slot trained = OneTrainingShortOfTheNextRank(prep);

            prep.CheckTrain(Slot.Bench(1), trained, out TrainInfo preview);

            Assert.AreEqual("promotion.ui.preview_promotes", PromotionCards.TrainNoteKey(preview));
        }

        [Test]
        public void TrainingIntoTheUpgradeLevelSaysItPromotes()
        {
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Upgrade) - 1, RunRules.PickLevel(PromotionPick.Branch));
            prep.PromoteUnit(Slot.Bench(0), PickOption.First);
            Slot trained = OneTrainingShortOfTheNextRank(prep);

            prep.CheckTrain(Slot.Bench(1), trained, out TrainInfo preview);

            Assert.AreEqual("promotion.ui.preview_promotes", PromotionCards.TrainNoteKey(preview));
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
            PrepState prep = PrepWith(RunRules.PickLevel(PromotionPick.Branch) - 1, RunRules.PickLevel(PromotionPick.Branch));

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

            Assert.IsNull(teaching.UnitToTeach(PrepWith(RunRules.PickLevel(PromotionPick.Branch) - 1).Roster));
        }

        /// <summary>A capstone catalog whose only entry gives <paramref name="unitClass"/> a first capstone with these text keys.</summary>
        private static CapstoneCatalogAsset CapstoneCatalogWith(UnitClass unitClass, string nameKey, string lineKey)
        {
            var capstones = UnityEngine.ScriptableObject.CreateInstance<CapstoneCatalogAsset>();
            var serialized = new SerializedObject(capstones);
            SerializedProperty classes = serialized.FindProperty("classes");
            classes.arraySize = 1;
            SerializedProperty entry = classes.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("unitClass").enumValueIndex = (int)unitClass;
            entry.FindPropertyRelative("first.nameKey").stringValue = nameKey;
            entry.FindPropertyRelative("first.lineKey").stringValue = lineKey;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return capstones;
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
