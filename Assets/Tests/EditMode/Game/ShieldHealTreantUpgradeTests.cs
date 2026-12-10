using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The 9 level-14 second upgrades whose new rule rides on a shield, a heal, a poison or a treant (step 5j.2 H2): each is its
    /// branch's move plus a rider, a mana block or a new treant, has its text, shows as the second card of the level-14 pick, and
    /// fights with its move. The rules themselves are checked in the simulation's ShieldHealTreantRuleTests.
    /// </summary>
    public class ShieldHealTreantUpgradeTests
    {
        private const string UNITS = "Assets/Data/Units/Temp_";
        private const string SUMMONS = "Assets/Data/Summons/Temp_";
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        /// <summary>Unit, branch, key of the upgrade's name and line, its rider, and what else changes: an added effect, or the summoned unit's name key.</summary>
        private static readonly object[] UPGRADES =
        {
            new object[] { "Templar", PickOption.First, "steadfast_line", AbilityRider.ShieldImmunity, null },
            new object[] { "Templar", PickOption.Second, "spear_wall", AbilityRider.ShieldThorns, null },
            new object[] { "Acolyte", PickOption.First, "blinding_light", AbilityRider.ShieldCharm, null },
            new object[] { "Acolyte", PickOption.Second, "cleansing_halo", AbilityRider.ShieldCleanse, null },
            new object[] { "Priest", PickOption.First, "smite", AbilityRider.OverhealSmite, null },
            new object[] { "Priest", PickOption.Second, "hold_on", AbilityRider.HoldOn, null },
            new object[] { "Plaguebringer", PickOption.Second, "choking_fog", AbilityRider.None, AbilityEffectKind.ManaBlock },
            new object[] { "GroveKeeper", PickOption.First, "snaring_saplings", AbilityRider.None, "unit.snaring_treant.name" },
            new object[] { "GroveKeeper", PickOption.Second, "heartwood", AbilityRider.None, "unit.heartwood_oak.name" },
        };

        private static int Level => RunRules.PickLevel(PromotionPick.Upgrade);

        private static UnitAsset Load(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(path + ".asset");
            Assert.IsNotNull(asset, "Missing " + path);
            return asset;
        }

        [TestCaseSource(nameof(UPGRADES))]
        public void TheUpgradeIsTheBranchMovePlusItsNewRule(string unit, PickOption branch, string key, AbilityRider rider, object added)
        {
            UnitAsset asset = Load(UNITS + unit);
            AbilityDefinition move = asset.ToDefinition(new MoveForm(branch)).Ability;
            AbilityDefinition upgrade = asset.ToDefinition(new MoveForm(branch, PickOption.Second)).Ability;

            Assert.IsTrue((branch == PickOption.First ? asset.FirstPromotion : asset.SecondPromotion).HasSecondUpgrade);
            Assert.AreEqual("ability." + key + ".name", upgrade.Name);
            Assert.AreEqual("ability.line." + key, upgrade.LineKey);
            Assert.AreEqual(move.Targeting, upgrade.Targeting);
            Assert.AreEqual(move.Trigger, upgrade.Trigger, "it keeps the branch move's trigger");
            Assert.AreEqual(rider, upgrade.Rider);
            Assert.That(move.Effects.Select(e => e.Kind), Is.SubsetOf(upgrade.Effects.Select(e => e.Kind)), "it keeps the branch move's effects");
            if (added is AbilityEffectKind kind)
            {
                Assert.AreEqual(move.Effects.Count + 1, upgrade.Effects.Count);
                Assert.That(upgrade.Effects.Select(e => e.Kind), Has.Member(kind));
            }
            else if (added is string summonedKey)
            {
                Assert.AreEqual(summonedKey, upgrade.Effects.Single().Summoned.Name, "it grows its own treant");
            }
            else
            {
                Assert.AreEqual(move.Effects.Count, upgrade.Effects.Count);
            }
        }

        [TestCaseSource(nameof(UPGRADES))]
        public void TheLevel14PickShowsTheUpgradeAsItsSecondCard(string unit, PickOption branch, string key, AbilityRider rider, object added)
        {
            UnitAsset asset = Load(UNITS + unit);
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            string Text(string textKey) => table.Get(textKey, GameTextTable.FALLBACK_LANGUAGE);

            CatalogEntry entry = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH).BuildCatalog().Entries.Single(e => e.Id == asset.NameKey);
            PromotionCard card = PromotionCards.ForUpgrade(asset, branch, PickOption.Second, Level, Text);

            Assert.IsTrue(entry.Options.Has(PromotionPick.Upgrade, branch, PickOption.Second), "2 cards at level 14");
            Assert.AreEqual(Text("ability." + key + ".name"), card.Name);
            Assert.That(card.Name, Does.Not.StartWith("#"), "the name's text exists");
            Assert.That(card.Line, Does.Not.Contain("#").And.Not.Contain("{"), "the line's text exists and every number is filled");
        }

        [TestCaseSource(nameof(UPGRADES))]
        public void TheUpgradedUnitFightsWithItsMove(string unit, PickOption branch, string key, AbilityRider rider, object added)
        {
            UnitDefinition upgraded = Load(UNITS + unit).ToDefinition(new MoveForm(branch, PickOption.Second));
            var allies = new TeamSetup(new[]
            {
                new UnitPlacement(upgraded, Level, new Cell(3, 1)),
                new UnitPlacement(new UnitDefinition("Ally", 2000, 10), 1, new Cell(2, 1)).StartingAtHalfHp(),
            });
            var enemy = new UnitDefinition("Enemy", 20000, 10, attackRange: 6);
            BattleResult result = BattleEngine.Simulate(3, allies, new TeamSetup(new[] { new UnitPlacement(enemy, 1, new Cell(3, 4)) }));

            Assert.That(result.Events.Any(e => e.Type == BattleEventType.Cast && e.UnitId == 0), Is.True, "it casts its upgraded move");
        }

        [Test]
        public void TheNewTreantsCarryTheirPassivesOnTheirBranchFormsStats()
        {
            UnitDefinition snaring = Load(SUMMONS + "SnaringTreant").ToDefinition();
            UnitDefinition heartwood = Load(SUMMONS + "HeartwoodOak").ToDefinition();
            UnitDefinition treant = Load(SUMMONS + "Treant").ToDefinition();
            UnitDefinition guardianOak = Load(SUMMONS + "GuardianOak").ToDefinition();

            Assert.AreEqual(UnitPassive.SnaringRoots, snaring.Passive);
            Assert.AreEqual(UnitPassive.Heartwood, heartwood.Passive);
            Assert.AreEqual((treant.MaxHp, treant.AttackDamage, treant.Armor), (snaring.MaxHp, snaring.AttackDamage, snaring.Armor));
            Assert.AreEqual((guardianOak.MaxHp, guardianOak.AttackDamage, guardianOak.Armor), (heartwood.MaxHp, heartwood.AttackDamage, heartwood.Armor));
        }

        [Test]
        public void AManaBlockedUnitShowsNoManaGainUntilTheBlockEnds()
        {
            var display = new UnitDisplayState(1000, 100);
            display.Apply(BattleEvent.StatusApplied(1, 0, 1, StatusKind.ManaBlock, 40));
            display.Apply(BattleEvent.Attacked(2, 0, 1));
            Assert.AreEqual(0, display.Mana);

            display.Apply(BattleEvent.StatusEnded(41, 0, StatusKind.ManaBlock));
            display.Apply(BattleEvent.Attacked(42, 0, 1));
            Assert.AreEqual(SimulationRules.MANA_PER_ATTACK, display.Mana);
        }
    }
}
