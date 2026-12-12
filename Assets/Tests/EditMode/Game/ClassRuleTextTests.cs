using System;
using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler.Tests
{
    /// <summary>
    /// The class rule on the unit card: every class has its two lines with their numbers filled in, the card shows the block only for a
    /// unit that carries a rule, the upgrade is on from level 11, the Ranger's range and the Druid's Thorns number are the fight's.
    /// </summary>
    public class ClassRuleTextTests
    {
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const string CONTENT_PATH = "Assets/Data/Run/Temp_RunContent.asset";
        private const int LEVEL_BELOW_UPGRADE = TraitRules.CLASS_UPGRADE_LEVEL - 1;

        private GameTextTable table;

        [SetUp]
        public void Load()
        {
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
        }

        private string English(string key)
        {
            return table.Get(key, "en");
        }

        private static UnitClass[] RuleClasses()
        {
            return Enum.GetValues(typeof(UnitClass)).Cast<UnitClass>().Where(c => c != UnitClass.Monster).ToArray();
        }

        private static UnitDefinition Unit(int classId, int attackRange = 2)
        {
            return new UnitDefinition("Unit", 100, 10, attackRange: attackRange, classId: classId);
        }

        [Test]
        public void EveryClassHasARuleLineAndAnUpgradeLineWithItsNumbers()
        {
            Assert.That(RuleClasses(), Has.Length.EqualTo(8));
            foreach (UnitClass unitClass in RuleClasses())
            {
                foreach (string line in new[] { ClassRuleText.Title(unitClass, English), ClassRuleText.BaseLine(unitClass, English), ClassRuleText.UpgradeLine(unitClass, 1, English) })
                {
                    StringAssert.DoesNotContain("{", line, unitClass.ToString());
                    StringAssert.DoesNotContain("#", line, unitClass.ToString());
                    Assert.That(line, Is.Not.Empty, unitClass.ToString());
                }

                StringAssert.StartsWith("Level " + TraitRules.CLASS_UPGRADE_LEVEL + ": ", ClassRuleText.UpgradeLine(unitClass, 1, English));
                StringAssert.StartsWith(unitClass.ToString(), ClassRuleText.Title(unitClass, English));
            }
        }

        [Test]
        public void TheLinesTakeTheirNumbersFromTheRules()
        {
            StringAssert.Contains(TraitRules.PALADIN_SHIELD_PERCENT + "%", ClassRuleText.BaseLine(UnitClass.Paladin, English));
            StringAssert.Contains(TraitRules.WIZARD_START_MANA + " mana", ClassRuleText.BaseLine(UnitClass.Wizard, English));
            StringAssert.Contains("4 s", ClassRuleText.BaseLine(UnitClass.Warlock, English));
            StringAssert.Contains(TraitRules.CURSE_DAMAGE_PERCENT + "%", ClassRuleText.BaseLine(UnitClass.Warlock, English));
            StringAssert.Contains("1.5 s", ClassRuleText.UpgradeLine(UnitClass.Rogue, 1, English));
            StringAssert.Contains("up to " + TraitRules.BARBARIAN_MAX_ENEMIES, ClassRuleText.UpgradeLine(UnitClass.Barbarian, 1, English));
        }

        [Test]
        public void TheUpgradeIsOnFromLevelEleven()
        {
            Assert.That(ClassRuleText.IsUpgradeOn(LEVEL_BELOW_UPGRADE), Is.False);
            Assert.That(ClassRuleText.IsUpgradeOn(TraitRules.CLASS_UPGRADE_LEVEL), Is.True);
            Assert.That(ClassRuleText.IsUpgradeOn(27), Is.True);
        }

        [Test]
        public void EveryClassUnitShowsTheRuleButAMonsterAndAGrownUnitDoNot()
        {
            for (int classId = ClassIds.PALADIN; classId <= ClassIds.BARBARIAN; classId++)
            {
                Assert.That(ClassRuleText.HasRule(Unit(classId), false), Is.True, "class " + classId);
                Assert.That(ClassRuleText.HasRule(Unit(classId), true), Is.False, "a grown unit, class " + classId);
            }

            Assert.That(ClassRuleText.HasRule(Unit((int)UnitClass.Monster), false), Is.False, "a Monster");
            Assert.That(ClassRuleText.HasRule(Unit(UnitDefinition.NO_CLASS), false), Is.False, "no class");
        }

        [Test]
        public void ATreantGrownInTheFightHasNoRuleBlockEvenThoughItsDefinitionIsADruid()
        {
            UnitDefinition treant = Unit(ClassIds.DRUID);

            InspectorSubject grown = InspectorSubject.FightUnit(treant, 12, null, UnityEngine.Color.white, false, true);
            InspectorSubject placed = InspectorSubject.FightUnit(treant, 12, null, UnityEngine.Color.white, false, false);

            Assert.That(ClassRuleText.HasRule(grown.Definition, grown.IsGrown), Is.False);
            Assert.That(ClassRuleText.HasRule(placed.Definition, placed.IsGrown), Is.True);
        }

        [Test]
        public void TheEnemyRosterUnitsShowTheirRuleAndMonstersDoNot()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            Assert.IsNotNull(asset, "Missing " + CONTENT_PATH);
            RunContent content = asset.BuildContent();
            int withRule = 0;
            foreach (EnemyGroup group in content.Groups.Groups.Where(g => g.Kind == GroupKind.Elite || g.Kind == GroupKind.Boss))
            {
                foreach (EnemyPlacement placement in group.Placements)
                {
                    UnitDefinition definition = asset.Units.DefinitionOf(placement.UnitId);
                    bool isMonster = definition.ClassId == (int)UnitClass.Monster || definition.ClassId == UnitDefinition.NO_CLASS;
                    Assert.That(ClassRuleText.HasRule(definition, false), Is.EqualTo(!isMonster), group.Id + " " + placement.UnitId);
                    withRule += isMonster ? 0 : 1;
                }
            }

            Assert.That(withRule, Is.GreaterThan(0), "some elite or boss unit is of a class");
        }

        [Test]
        public void ARangerShowsTheExtraRangeFromLevelElevenAndOthersNever()
        {
            UnitDefinition ranger = Unit(ClassIds.RANGER, attackRange: 4);

            Assert.That(ClassRuleText.RangeOf(ranger, LEVEL_BELOW_UPGRADE, false), Is.EqualTo(4));
            Assert.That(ClassRuleText.RangeOf(ranger, TraitRules.CLASS_UPGRADE_LEVEL, false), Is.EqualTo(4 + TraitRules.RANGER_BONUS_RANGE));
            Assert.That(ClassRuleText.RangeOf(ranger, 20, true), Is.EqualTo(4), "a grown unit gets no bonus");
            Assert.That(ClassRuleText.RangeOf(Unit(ClassIds.WIZARD, attackRange: 4), 20, false), Is.EqualTo(4));
        }

        [Test]
        public void TheRangeTheCardShowsIsTheRangeTheFightGives()
        {
            UnitDefinition ranger = Unit(ClassIds.RANGER, attackRange: 3);
            foreach (int level in new[] { LEVEL_BELOW_UPGRADE, TraitRules.CLASS_UPGRADE_LEVEL })
            {
                var state = new BattleState(1, new TeamSetup(new[] { new UnitPlacement(ranger, level, new Cell(3, 1)) }),
                    new TeamSetup(new[] { new UnitPlacement(Unit(UnitDefinition.NO_CLASS), 1, new Cell(3, 4)) }));

                Assert.That(state.Units[0].AttackRange, Is.EqualTo(ClassRuleText.RangeOf(ranger, level, false)), "level " + level);
            }
        }

        [Test]
        public void TheDruidsThornsNumberIsWhatTheThornbushGets()
        {
            foreach (int level in new[] { TraitRules.CLASS_UPGRADE_LEVEL, 15, 20 })
            {
                var druid = new UnitDefinition("Oak", 100, 1, attackRange: 1, critEvery: 0, classId: ClassIds.DRUID);
                var hitter = new UnitDefinition("Hitter", 10000, 100, attackRange: 1, critEvery: 0);
                BattleResult result = BattleEngine.Simulate(1,
                    new TeamSetup(new[] { new UnitPlacement(druid, level, new Cell(3, 2)) }),
                    new TeamSetup(new[] { new UnitPlacement(hitter, 1, new Cell(3, 3)) }));

                BattleEvent thorns = result.Events.First(e => e.Type == BattleEventType.Damaged && e.IsThorns);

                Assert.That(thorns.Amount, Is.EqualTo(ClassRuleText.ThornbushThorns(level)), "level " + level);
            }
        }

        [Test]
        public void BelowLevelElevenTheDruidsLineShowsTheNumberOfLevelEleven()
        {
            Assert.That(ClassRuleText.ThornbushThorns(1), Is.EqualTo(ClassRuleText.ThornbushThorns(TraitRules.CLASS_UPGRADE_LEVEL)));
            Assert.That(ClassRuleText.UpgradeLine(UnitClass.Druid, 3, English), Is.EqualTo(ClassRuleText.UpgradeLine(UnitClass.Druid, TraitRules.CLASS_UPGRADE_LEVEL, English)));
            Assert.That(ClassRuleText.ThornbushThorns(20), Is.GreaterThan(ClassRuleText.ThornbushThorns(TraitRules.CLASS_UPGRADE_LEVEL)));
        }

        [Test]
        public void TheCapstoneLinesNoLongerTalkAboutClassTraits()
        {
            StringAssert.Contains("Rogue rule", English("capstone.shadow_step.line"));
            foreach (string key in new[] { "capstone.regrowth.line", "capstone.curse_link.line", "capstone.shadow_step.line" })
            {
                StringAssert.DoesNotContain("trait", English(key), key);
            }
        }

        [Test]
        public void TheCardsNoteHidesWhileTheReleaseButtonShowsAndStaysWithoutOne()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            RunContent content = asset.BuildContent();
            RunState run = RunState.Start(content, 5101);
            run.Prep.AcquireUnit(content.Units.Entries.First(), 1, 0);
            OwnedUnit owned = run.Prep.Roster.Get(Slot.Bench(0));
            VisualElement root = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Party/UnitCard.uxml").Instantiate();
            var inspector = new UnitInspector(root);
            Label note = root.Q<Label>("inspector-note");
            Button release = root.Q<Button>("inspector-release");

            inspector.Show(InspectorSubject.Owned(asset.Units, owned, run.Prep.Classes, Color.white, canRelease: true));

            Assert.That(release.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(note.style.display.value, Is.EqualTo(DisplayStyle.None), "the button says it");

            inspector.Show(InspectorSubject.Owned(asset.Units, owned, run.Prep.Classes, Color.white, canRelease: false));

            Assert.That(release.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(note.style.display.value, Is.EqualTo(DisplayStyle.Flex), "no button: the note says how to release");
        }
    }
}
