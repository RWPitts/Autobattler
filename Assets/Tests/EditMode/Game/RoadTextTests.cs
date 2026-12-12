using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>The road's hover boxes: each node's title and what it lists before and after its pick, with every text key in Text.csv.</summary>
    public class RoadTextTests
    {
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string UNIT_PATH = "Assets/Data/Units/Temp_Shieldbearer.asset";
        private const int LEVEL = 3;

        private static readonly UnitClass[] CHOICES = { UnitClass.Rogue, UnitClass.Druid, UnitClass.Barbarian };

        private GameTextTable table;
        private UnitCatalogAsset catalog;
        private UnitAsset asset;
        private CatalogEntry entry;

        [SetUp]
        public void Load()
        {
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(UNIT_PATH);
            entry = catalog.BuildCatalog().Find(asset.NameKey);
        }

        private string English(string key)
        {
            string text = table.Get(key, "en");
            Assert.IsFalse(text.StartsWith("#"), "No text for " + key);
            return text;
        }

        private UnitRoad Road(UnitPicks picks = default)
        {
            return new UnitRoad(asset, entry, catalog.Capstones, LEVEL, picks, CHOICES, Array.Empty<LadderNode>());
        }

        private string[] Body(LadderKind kind, UnitPicks picks = default)
        {
            string body = RoadText.Body(Road(picks), kind, English);
            StringAssert.DoesNotContain("{", body, kind.ToString());
            return body.Split(new[] { "\n\n" }, StringSplitOptions.None);
        }

        private string BranchName(PickOption branch)
        {
            return PromotionCards.ForBranch(asset, branch, LEVEL, English).Name;
        }

        private string UpgradeName(PickOption branch, PickOption upgrade)
        {
            return PromotionCards.ForUpgrade(asset, branch, upgrade, LEVEL, English).Name;
        }

        private string CapstoneName(PickOption option)
        {
            return English(catalog.Capstones.Get(asset.UnitClass, option).NameKey);
        }

        [Test]
        public void EveryNodesTitleIsLedByItsLevel()
        {
            foreach (LadderKind kind in Enum.GetValues(typeof(LadderKind)))
            {
                string title = RoadText.Title(new LadderNode(14, kind, LadderState.Locked), English);

                Assert.AreEqual("Level 14: " + English(RoadText.NameKeyOf(kind)), title);
            }
        }

        [Test]
        public void TheBranchNodeShowsBothBranchesThenTheOneTaken()
        {
            string[] locked = Body(LadderKind.Branch);
            string[] taken = Body(LadderKind.Branch, new UnitPicks(PickOption.Second));

            Assert.AreEqual(2, locked.Length);
            StringAssert.Contains(BranchName(PickOption.First), locked[0]);
            StringAssert.Contains(BranchName(PickOption.Second), locked[1]);
            Assert.AreEqual(1, taken.Length);
            StringAssert.Contains(BranchName(PickOption.Second), taken[0]);
        }

        [Test]
        public void TheUpgradeNodeListsAllUpgradesByBranchUntilTheBranchIsPicked()
        {
            string body = string.Join("\n\n", Body(LadderKind.Upgrade));

            foreach (PickOption branch in new[] { PickOption.First, PickOption.Second })
            {
                StringAssert.Contains(string.Format(English("road.after_branch"), BranchName(branch)), body);
                StringAssert.Contains(UpgradeName(branch, PickOption.First), body);
                StringAssert.Contains(UpgradeName(branch, PickOption.Second), body);
            }
        }

        [Test]
        public void TheUpgradeNodeShowsTheBranchsUpgradesThenTheOneTaken()
        {
            string[] open = Body(LadderKind.Upgrade, new UnitPicks(PickOption.First));
            string[] taken = Body(LadderKind.Upgrade, new UnitPicks(PickOption.First, PickOption.Second));

            Assert.AreEqual(2, open.Length);
            StringAssert.Contains(UpgradeName(PickOption.First, PickOption.First), open[0]);
            StringAssert.Contains(UpgradeName(PickOption.First, PickOption.Second), open[1]);
            Assert.AreEqual(1, taken.Length);
            StringAssert.Contains(UpgradeName(PickOption.First, PickOption.Second), taken[0]);
        }

        [Test]
        public void TheCapstoneNodeShowsBothCapstonesThenTheOneTaken()
        {
            string[] locked = Body(LadderKind.Capstone);
            string[] taken = Body(LadderKind.Capstone, new UnitPicks(PickOption.First, PickOption.First, PickOption.Second));

            Assert.AreEqual(2, locked.Length);
            StringAssert.Contains(CapstoneName(PickOption.First), locked[0]);
            StringAssert.Contains(CapstoneName(PickOption.Second), locked[1]);
            Assert.AreEqual(1, taken.Length);
            StringAssert.Contains(CapstoneName(PickOption.Second), taken[0]);
        }

        [Test]
        public void TheAscensionNodeShowsTheRulesOnOfferThenTheOneTaken()
        {
            string[] locked = Body(LadderKind.Ascension);
            string[] taken = Body(LadderKind.Ascension, new UnitPicks(PickOption.First, ascended: UnitClass.Druid));

            Assert.AreEqual(1 + CHOICES.Length, locked.Length);
            Assert.AreEqual(English("road.ascension"), locked[0]);
            for (int i = 0; i < CHOICES.Length; i++)
            {
                StringAssert.Contains(ClassRuleText.Title(CHOICES[i], English), locked[i + 1]);
                StringAssert.Contains(ClassRuleText.BaseLine(CHOICES[i], English), locked[i + 1]);
            }

            Assert.AreEqual(1, taken.Length);
            StringAssert.Contains(ClassRuleText.Title(UnitClass.Druid, English), taken[0]);
        }

        [Test]
        public void TheLegendNodeShowsTheCapstoneNotPicked()
        {
            string[] before = Body(LadderKind.Legend);
            string[] after = Body(LadderKind.Legend, new UnitPicks(PickOption.First, PickOption.First, PickOption.First));

            Assert.AreEqual(3, before.Length, "a lead line and both capstones");
            Assert.AreEqual(2, after.Length, "a lead line and the other capstone");
            StringAssert.Contains(CapstoneName(PickOption.Second), after[1]);
            StringAssert.DoesNotContain(CapstoneName(PickOption.First), after[1]);
        }

        [Test]
        public void TheSlotAndClassUpgradeNodesSayWhatTheyGive()
        {
            Assert.AreEqual(English("road.second_slot"), Body(LadderKind.SecondSlot).Single());
            Assert.AreEqual(English("road.third_slot"), Body(LadderKind.ThirdSlot).Single());
            string upgrade = Body(LadderKind.ClassUpgrade).Single();
            Assert.AreEqual(ClassRuleText.UpgradeText(asset.UnitClass, LEVEL, English), upgrade);
            StringAssert.DoesNotContain("Level", upgrade, "the box's title already has the level");
        }
    }
}
