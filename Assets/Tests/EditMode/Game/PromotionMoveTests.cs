using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>A unit asset's promotion branches: which move each form fights with, and a promoted unit taking its branch move into a fight.</summary>
    public class PromotionMoveTests
    {
        private const string ID = "unit.test.name";
        private const int MAX_HP = 640;
        private const int BASE_DAMAGE = 50;
        private const int THORNS = 12;
        private const int MASTERED_DAMAGE = 80;

        private UnitAsset asset;

        /// <summary>A unit whose base move is a damage ability; branch 1 swaps it for Thorns, mastered for a bigger hit; branch 2 is left empty.</summary>
        [SetUp]
        public void CreateAsset()
        {
            asset = ScriptableObject.CreateInstance<UnitAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("nameKey").stringValue = ID;
            serialized.FindProperty("maxHp").intValue = MAX_HP;
            serialized.FindProperty("abilityNameKey").stringValue = "ability.base.name";
            AddDamage(serialized.FindProperty("abilityEffects"), BASE_DAMAGE);
            serialized.FindProperty("firstPromotion.move.passive").intValue = (int)UnitPassive.Thorns;
            serialized.FindProperty("firstPromotion.move.passiveAmount").intValue = THORNS;
            serialized.FindProperty("firstPromotion.mastered.nameKey").stringValue = "ability.mastered.name";
            AddDamage(serialized.FindProperty("firstPromotion.mastered.effects"), MASTERED_DAMAGE);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void DestroyAsset()
        {
            Object.DestroyImmediate(asset);
        }

        private static void AddDamage(SerializedProperty effects, int amount)
        {
            effects.arraySize = 1;
            SerializedProperty effect = effects.GetArrayElementAtIndex(0);
            effect.FindPropertyRelative("kind").intValue = (int)AbilityEffectKind.Damage;
            effect.FindPropertyRelative("amount").intValue = amount;
        }

        [Test]
        public void TheBaseFormKeepsTheBaseMove()
        {
            UnitDefinition definition = asset.ToDefinition(MoveForm.Base);

            Assert.AreEqual("ability.base.name", definition.Ability.Name);
            Assert.AreEqual(UnitPassive.None, definition.Passive);
            Assert.AreEqual(asset.ToDefinition().Ability.Name, definition.Ability.Name, "the parameterless overload is the base form");
        }

        [Test]
        public void ABranchSwapsOnlyTheMove()
        {
            UnitDefinition definition = asset.ToDefinition(new MoveForm(PickOption.First));

            Assert.IsNull(definition.Ability);
            Assert.AreEqual(UnitPassive.Thorns, definition.Passive);
            Assert.AreEqual(THORNS, definition.PassiveAmount);
            Assert.AreEqual(ID, definition.Name);
            Assert.AreEqual(MAX_HP, definition.MaxHp);
        }

        [Test]
        public void AMasteredBranchFightsWithItsMasteredMove()
        {
            UnitDefinition definition = asset.ToDefinition(new MoveForm(PickOption.First, PickOption.First));

            Assert.AreEqual("ability.mastered.name", definition.Ability.Name);
            Assert.AreEqual(MASTERED_DAMAGE, definition.Ability.Effects[0].Amount);
            Assert.AreEqual(UnitPassive.None, definition.Passive);
        }

        [Test]
        public void AnEmptyBranchFallsBackToTheBaseMove()
        {
            Assert.AreEqual("ability.base.name", asset.ToDefinition(new MoveForm(PickOption.Second)).Ability.Name);
            Assert.AreEqual("ability.base.name", asset.ToDefinition(new MoveForm(PickOption.Second, PickOption.First)).Ability.Name);
        }

        [Test]
        public void AnEmptyMasteredMoveKeepsTheBranchsMove()
        {
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("firstPromotion.mastered.effects").arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(UnitPassive.Thorns, asset.ToDefinition(new MoveForm(PickOption.First, PickOption.First)).Passive);
        }

        [Test]
        public void AnEmptySecondUpgradeKeepsTheBranchsMove()
        {
            Assert.IsFalse(asset.FirstPromotion.HasSecondUpgrade);
            Assert.AreEqual(UnitPassive.Thorns, asset.ToDefinition(new MoveForm(PickOption.First, PickOption.Second)).Passive);
        }

        [Test]
        public void APromotedUnitTakesItsBranchMoveIntoTheFight()
        {
            var entry = new CatalogEntry(ID, 1, UnitClass.Paladin);
            var entries = new System.Collections.Generic.List<CatalogEntry> { entry };
            for (int i = 1; i < RunRules.CLASS_COUNT; i++)
            {
                entries.Add(new CatalogEntry(((UnitClass)i).ToString(), 1, (UnitClass)i));
            }

            var prep = new PrepState(new UnitCatalog(entries), 1, 0);
            prep.AcquireUnit(entry, RunRules.PickLevel(PromotionPick.Branch), 0);
            prep.AcquireUnit(entry, RunRules.PickLevel(PromotionPick.Branch), 0);
            prep.PromoteUnit(Slot.Bench(0), PickOption.First);
            prep.MoveUnit(Slot.Bench(0), Slot.Board(new Cell(0, 0)));
            prep.MoveUnit(Slot.Bench(1), Slot.Board(new Cell(1, 0)));

            TeamSetup team = prep.BuildTeam((id, form) => asset.ToDefinition(form));

            Assert.AreEqual(UnitPassive.Thorns, team.Placements[0].Definition.Passive, "the promoted unit");
            Assert.AreEqual("ability.base.name", team.Placements[1].Definition.Ability.Name, "the unpromoted copy");
        }
    }
}
