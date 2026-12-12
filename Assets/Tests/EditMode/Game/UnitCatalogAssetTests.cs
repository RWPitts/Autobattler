using System.Collections.Generic;
using System.IO;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks the Temp_UnitCatalog asset: its order, prices and classes, and that every unit asset converts and is named in Text.csv.</summary>
    public class UnitCatalogAssetTests
    {
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string UNITS_FOLDER = "Assets/Data/Units";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        private static readonly (string id, int firstAct, UnitClass unitClass)[] EXPECTED =
        {
            ("unit.crusader.name", 4, UnitClass.Paladin),
            ("unit.nightblade.name", 7, UnitClass.Rogue),
            ("unit.rootcaller.name", 1, UnitClass.Druid),
            ("unit.pyromancer.name", 1, UnitClass.Wizard),
            ("unit.priest.name", 1, UnitClass.Cleric),
            ("unit.trapper.name", 4, UnitClass.Ranger),
            ("unit.cultist.name", 4, UnitClass.Warlock),
            ("unit.marauder.name", 1, UnitClass.Barbarian),
            ("unit.backstabber.name", 4, UnitClass.Rogue),
            ("unit.shieldbearer.name", 1, UnitClass.Paladin),
            ("unit.templar.name", 7, UnitClass.Paladin),
            ("unit.acolyte.name", 4, UnitClass.Cleric),
            ("unit.high_priest.name", 7, UnitClass.Cleric),
            ("unit.bramblekin.name", 4, UnitClass.Druid),
            ("unit.berserker.name", 4, UnitClass.Barbarian),
            ("unit.frostcaller.name", 4, UnitClass.Wizard),
            ("unit.stormcaller.name", 7, UnitClass.Wizard),
            ("unit.longbow.name", 7, UnitClass.Ranger),
            ("unit.sharpshooter.name", 1, UnitClass.Ranger),
            ("unit.hexer.name", 1, UnitClass.Warlock),
            ("unit.plaguebringer.name", 7, UnitClass.Warlock),
            ("unit.cutpurse.name", 1, UnitClass.Rogue),
            ("unit.raider.name", 7, UnitClass.Barbarian),
            ("unit.grove_keeper.name", 7, UnitClass.Druid),
        };

        private UnitCatalogAsset asset;

        [SetUp]
        public void LoadCatalog()
        {
            asset = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            Assert.IsNotNull(asset, "Missing " + CATALOG_PATH);
        }

        [Test]
        public void BuildsTheTwentyFourEntriesInTheFixedOrderWithTheirFirstActsAndClasses()
        {
            UnitCatalog catalog = asset.BuildCatalog();

            Assert.AreEqual(EXPECTED.Length, catalog.Entries.Count);
            for (int i = 0; i < EXPECTED.Length; i++)
            {
                Assert.AreEqual(EXPECTED[i].id, catalog.Entries[i].Id, "id of entry " + i);
                Assert.AreEqual(EXPECTED[i].firstAct, catalog.Entries[i].FirstAct, "first Act of " + EXPECTED[i].id);
                Assert.AreEqual(EXPECTED[i].unitClass, catalog.Entries[i].Class, "class of " + EXPECTED[i].id);
            }
        }

        [Test]
        public void HasAtLeastOneUnitOfEachClass()
        {
            var classes = new HashSet<UnitClass>();
            foreach (CatalogEntry entry in asset.BuildCatalog().Entries)
            {
                classes.Add(entry.Class);
            }

            Assert.AreEqual(RunRules.CLASS_COUNT, classes.Count);
        }

        [Test]
        public void LooksUpEveryCatalogIdAsADefinitionOfTheSameClass()
        {
            foreach (CatalogEntry entry in asset.BuildCatalog().Entries)
            {
                UnitDefinition definition = asset.DefinitionOf(entry.Id);

                Assert.AreEqual(entry.Id, definition.Name);
                Assert.AreEqual((int)entry.Class, definition.ClassId, "class id of " + entry.Id);
                Assert.IsNotNull(asset.Get(entry.Id).BodySprite, "No sprite for " + entry.Id);
            }
        }

        [Test]
        public void TheBackstabberIsARogueWithTheBackstabPassiveAndNoAbility()
        {
            UnitDefinition backstabber = asset.DefinitionOf("unit.backstabber.name");
            UnitAsset rogue = asset.Get("unit.nightblade.name");

            Assert.AreEqual(UnitPassive.Backstab, backstabber.Passive);
            Assert.IsNull(backstabber.Ability);
            Assert.AreEqual(UnitPassive.None, asset.DefinitionOf("unit.nightblade.name").Passive);
            Assert.AreSame(rogue.BodySprite, asset.Get("unit.backstabber.name").BodySprite, "it shares the Rogue drawing");
        }

        [Test]
        public void AnUnknownIdThrows()
        {
            Assert.Throws<KeyNotFoundException>(() => asset.DefinitionOf("unit.nobody.name"));
        }

        [Test]
        public void EveryUnitAssetIsInTheCatalogConvertsAndHasAMoveAndText()
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            string[] guids = AssetDatabase.FindAssets("t:UnitAsset", new[] { UNITS_FOLDER });
            Assert.AreEqual(EXPECTED.Length, guids.Length);

            foreach (string guid in guids)
            {
                var unit = AssetDatabase.LoadAssetAtPath<UnitAsset>(AssetDatabase.GUIDToAssetPath(guid));
                UnitDefinition definition = unit.ToDefinition();

                Assert.IsNotNull(asset.Get(unit.NameKey), unit.name + " is not in the catalog.");
                string moveNameKey = AbilitySummary.MoveNameKey(definition);
                Assert.IsNotNull(moveNameKey, unit.name + " has neither an ability nor a passive.");
                Assert.IsFalse(table.Get(definition.Name, "en").StartsWith("#"), "No text for " + definition.Name);
                Assert.IsFalse(table.Get(moveNameKey, "en").StartsWith("#"), "No text for " + moveNameKey);
                Assert.IsFalse(AbilitySummary.Build(definition, 1, key => table.Get(key, "en")).StartsWith("#"), "No summary text for " + unit.name);
            }
        }

        [Test]
        public void TheCatalogFeedsAPrepStateWhoseBoardFights()
        {
            var state = new PrepState(asset.BuildCatalog(), 5, 50);
            Assert.AreEqual(PrepResult.Ok, state.ClaimFace(0));
            Assert.AreEqual(PrepResult.Ok, state.MoveUnit(Slot.Bench(0), Slot.Board(new Cell(3, 1))));

            TeamSetup team = state.BuildTeam(asset.DefinitionOf);
            var enemy = new TeamSetup(new[] { new UnitPlacement(asset.DefinitionOf("unit.crusader.name"), 1, new Cell(3, 3)) });
            BattleResult result = BattleEngine.Simulate(1, team, enemy);

            Assert.AreEqual(1, team.Placements.Count);
            Assert.AreEqual(BattleEventType.FightEnded, result.Events[result.Events.Count - 1].Type);
        }

        [Test]
        public void AMonsterResolvesThroughDefinitionOfButIsNeverSold()
        {
            var shopUnit = ScriptableObject.CreateInstance<UnitAsset>();
            var monster = ScriptableObject.CreateInstance<UnitAsset>();
            var catalog = ScriptableObject.CreateInstance<UnitCatalogAsset>();
            try
            {
                Configure(shopUnit, "unit.test_shop.name", UnitClass.Paladin, 500);
                Configure(monster, "unit.test_monster.name", UnitClass.Monster, 777);
                var serialized = new SerializedObject(catalog);
                AddTo(serialized.FindProperty("units"), shopUnit);
                AddTo(serialized.FindProperty("monsters"), monster);
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Assert.AreEqual(500, catalog.DefinitionOf("unit.test_shop.name").MaxHp);
                Assert.AreEqual(777, catalog.DefinitionOf("unit.test_monster.name").MaxHp);
                Assert.AreEqual((int)UnitClass.Monster, catalog.DefinitionOf("unit.test_monster.name").ClassId);
                Assert.AreEqual(1, catalog.BuildCatalog().Entries.Count);
                Assert.IsNull(catalog.BuildCatalog().Find("unit.test_monster.name"));
                Assert.Throws<KeyNotFoundException>(() => catalog.Get("unit.test_monster.name"));
                Assert.Throws<KeyNotFoundException>(() => catalog.DefinitionOf("unit.test_missing.name"));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(monster);
                Object.DestroyImmediate(shopUnit);
            }
        }

        private static void Configure(UnitAsset unit, string nameKey, UnitClass unitClass, int maxHp)
        {
            var serialized = new SerializedObject(unit);
            serialized.FindProperty("nameKey").stringValue = nameKey;
            serialized.FindProperty("unitClass").enumValueIndex = (int)unitClass;
            serialized.FindProperty("maxHp").intValue = maxHp;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddTo(SerializedProperty list, UnitAsset unit)
        {
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = unit;
        }
    }
}
