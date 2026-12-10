using System.IO;
using System.Linq;
using System.Reflection;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The 18 level-14 second upgrades of passive moves (step 5j.2 H3a and H3b): each is a new passive on the unit asset that belongs to
    /// every family of its branch's passive (so it keeps the branch's rule), has its text, and shows as the second card of the
    /// level-14 pick. The rules themselves are checked in the simulation's PassiveUpgradeRuleTests.
    /// </summary>
    public class PassiveUpgradeTests
    {
        private const string UNITS = "Assets/Data/Units/Temp_";
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        /// <summary>Unit, branch, the branch's passive, the upgrade's passive and its text key.</summary>
        private static readonly object[] UPGRADES =
        {
            new object[] { "Shieldbearer", PickOption.First, UnitPassive.Sentinel, UnitPassive.Intercept, "intercept" },
            new object[] { "Shieldbearer", PickOption.Second, UnitPassive.Bulwark, UnitPassive.StandFast, "stand_fast" },
            new object[] { "HighPriest", PickOption.First, UnitPassive.GuardianSpirit, UnitPassive.SpiritRebuke, "spirit_rebuke" },
            new object[] { "HighPriest", PickOption.Second, UnitPassive.MartyrsGrace, UnitPassive.LastRites, "last_rites" },
            new object[] { "Bramblekin", PickOption.First, UnitPassive.BrambleHide, UnitPassive.PoisonBarbs, "poison_barbs" },
            new object[] { "Bramblekin", PickOption.Second, UnitPassive.Thicket, UnitPassive.SnaringThicket, "snaring_thicket" },
            new object[] { "Frostcaller", PickOption.First, UnitPassive.Permafrost, UnitPassive.IceArmor, "ice_armor" },
            new object[] { "Frostcaller", PickOption.Second, UnitPassive.GlacialWall, UnitPassive.ColdSnap, "cold_snap" },
            new object[] { "Sharpshooter", PickOption.First, UnitPassive.Overwatch, UnitPassive.KnockbackShot, "knockback_shot" },
            new object[] { "Sharpshooter", PickOption.Second, UnitPassive.Spotter, UnitPassive.Execute, "execute" },
            new object[] { "Berserker", PickOption.First, UnitPassive.BloodFrenzy, UnitPassive.RecklessLeap, "reckless_leap" },
            new object[] { "Berserker", PickOption.Second, UnitPassive.WarCry, UnitPassive.BattleTrance, "battle_trance" },
            new object[] { "Raider", PickOption.First, UnitPassive.RaidTheCamp, UnitPassive.SilentRaid, "silent_raid" },
            new object[] { "Raider", PickOption.Second, UnitPassive.Spearhead, UnitPassive.BattleCharge, "battle_charge" },
            new object[] { "Cutpurse", PickOption.First, UnitPassive.Snatch, UnitPassive.Distract, "distract" },
            new object[] { "Cutpurse", PickOption.Second, UnitPassive.GangUp, UnitPassive.CutAndRun, "cut_and_run" },
            new object[] { "Backstabber", PickOption.First, UnitPassive.GuttingStrike, UnitPassive.ManaCut, "mana_cut" },
            new object[] { "Backstabber", PickOption.Second, UnitPassive.ShadowFlank, UnitPassive.EdgeAmbush, "edge_ambush" },
        };

        private const int UNIT_COUNT = 24;

        private static int Level => RunRules.PickLevel(PromotionPick.Upgrade);

        private static UnitAsset Load(string unit)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(UNITS + unit + ".asset");
            Assert.IsNotNull(asset, "Missing " + unit);
            return asset;
        }

        [TestCaseSource(nameof(UPGRADES))]
        public void TheUpgradeIsANewPassiveInEveryFamilyOfItsBranchsPassive(string unit, PickOption branch, UnitPassive branchPassive, UnitPassive upgradePassive, string key)
        {
            UnitAsset asset = Load(unit);
            UnitDefinition move = asset.ToDefinition(new MoveForm(branch));
            UnitDefinition upgrade = asset.ToDefinition(new MoveForm(branch, PickOption.Second));

            Assert.IsTrue((branch == PickOption.First ? asset.FirstPromotion : asset.SecondPromotion).HasSecondUpgrade);
            Assert.AreEqual(branchPassive, move.Passive);
            Assert.AreEqual(upgradePassive, upgrade.Passive);
            Assert.IsNull(upgrade.Ability, "a passive stays a passive");
            Assert.AreEqual(move.PassiveAmount, upgrade.PassiveAmount, "it keeps the branch's number");

            foreach (MethodInfo family in typeof(PassiveFamily).GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                bool InFamily(UnitPassive passive) => (bool)family.Invoke(null, new object[] { passive });
                Assert.AreEqual(InFamily(branchPassive), InFamily(upgradePassive), family.Name);
            }
        }

        [TestCaseSource(nameof(UPGRADES))]
        public void TheLevel14PickShowsTheUpgradeAsItsSecondCard(string unit, PickOption branch, UnitPassive branchPassive, UnitPassive upgradePassive, string key)
        {
            UnitAsset asset = Load(unit);
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            string Text(string textKey) => table.Get(textKey, GameTextTable.FALLBACK_LANGUAGE);

            CatalogEntry entry = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH).BuildCatalog().Entries.Single(e => e.Id == asset.NameKey);
            PromotionCard card = PromotionCards.ForUpgrade(asset, branch, PickOption.Second, Level, Text);

            Assert.IsTrue(entry.Options.Has(PromotionPick.Upgrade, branch, PickOption.Second), "2 cards at level 14");
            Assert.AreEqual(Text("passive." + key + ".name"), card.Name);
            Assert.That(card.Name, Does.Not.StartWith("#"), "the name's text exists");
            Assert.That(card.Line, Does.Not.Contain("#").And.Not.Contain("{"), "the line's text exists and every number is filled");
        }

        [Test]
        public void EveryUnitOffers2Level14CardsOnBothBranches()
        {
            UnitCatalog catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH).BuildCatalog();

            Assert.AreEqual(UNIT_COUNT, catalog.Entries.Count);
            foreach (CatalogEntry entry in catalog.Entries)
            {
                foreach (PickOption branch in new[] { PickOption.First, PickOption.Second })
                {
                    Assert.IsTrue(entry.Options.Has(PromotionPick.Upgrade, branch, PickOption.First), entry.Id + " mastery, branch " + branch);
                    Assert.IsTrue(entry.Options.Has(PromotionPick.Upgrade, branch, PickOption.Second), entry.Id + " second upgrade, branch " + branch);
                }
            }
        }
    }
}
