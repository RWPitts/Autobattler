using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    public class UnitAssetTests
    {
        private UnitAsset asset;

        [SetUp]
        public void CreateAsset()
        {
            asset = ScriptableObject.CreateInstance<UnitAsset>();
        }

        [TearDown]
        public void DestroyAsset()
        {
            Object.DestroyImmediate(asset);
        }

        [Test]
        public void ConvertsEveryStat()
        {
            SerializedObject serialized = new SerializedObject(asset);
            serialized.FindProperty("nameKey").stringValue = "unit.test.name";
            serialized.FindProperty("maxHp").intValue = 640;
            serialized.FindProperty("attackDamage").intValue = 33;
            serialized.FindProperty("attackDamageType").enumValueIndex = (int)DamageType.Magic;
            serialized.FindProperty("armor").intValue = 12;
            serialized.FindProperty("magicResist").intValue = 7;
            serialized.FindProperty("attackRange").intValue = 4;
            serialized.FindProperty("attackInterval").intValue = 17;
            serialized.FindProperty("moveInterval").intValue = 9;
            serialized.FindProperty("critEvery").intValue = 3;
            serialized.FindProperty("maxMana").intValue = 55;
            serialized.FindProperty("unitClass").enumValueIndex = (int)UnitClass.Ranger;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            UnitDefinition definition = asset.ToDefinition();

            Assert.AreEqual("unit.test.name", definition.Name);
            Assert.AreEqual(640, definition.MaxHp);
            Assert.AreEqual(33, definition.AttackDamage);
            Assert.AreEqual(DamageType.Magic, definition.AttackDamageType);
            Assert.AreEqual(12, definition.Armor);
            Assert.AreEqual(7, definition.MagicResist);
            Assert.AreEqual(4, definition.AttackRange);
            Assert.AreEqual(17, definition.AttackInterval);
            Assert.AreEqual(9, definition.MoveInterval);
            Assert.AreEqual(3, definition.CritEvery);
            Assert.AreEqual(55, definition.MaxMana);
            Assert.AreEqual((int)UnitClass.Ranger, definition.ClassId);
        }

        [Test]
        public void WithNoEffectsThereIsNoAbility()
        {
            Assert.IsNull(asset.ToDefinition().Ability);
        }

        [Test]
        public void ConvertsEveryAbilityEffectInOrder()
        {
            SerializedObject serialized = new SerializedObject(asset);
            serialized.FindProperty("abilityNameKey").stringValue = "ability.test.name";
            serialized.FindProperty("abilityTargeting").enumValueIndex = (int)AbilityTargeting.EnemyBackline;
            SerializedProperty effects = serialized.FindProperty("abilityEffects");
            effects.arraySize = 3;
            SetEffect(effects.GetArrayElementAtIndex(0), AbilityEffectKind.Leap, DamageType.Physical, 0, 0);
            SetEffect(effects.GetArrayElementAtIndex(1), AbilityEffectKind.Damage, DamageType.Magic, 90, 2);
            SetEffect(effects.GetArrayElementAtIndex(2), AbilityEffectKind.Stun, DamageType.Physical, 30, 0);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AbilityDefinition ability = asset.ToDefinition().Ability;

            Assert.AreEqual("ability.test.name", ability.Name);
            Assert.AreEqual(AbilityTargeting.EnemyBackline, ability.Targeting);
            Assert.AreEqual(3, ability.Effects.Count);
            Assert.AreEqual(AbilityEffectKind.Leap, ability.Effects[0].Kind);
            Assert.AreEqual(AbilityEffectKind.Damage, ability.Effects[1].Kind);
            Assert.AreEqual(DamageType.Magic, ability.Effects[1].DamageType);
            Assert.AreEqual(90, ability.Effects[1].Amount);
            Assert.AreEqual(2, ability.Effects[1].Radius);
            Assert.AreEqual(AbilityEffectKind.Stun, ability.Effects[2].Kind);
            Assert.AreEqual(30, ability.Effects[2].Amount);
        }

        [Test]
        public void ConvertsHealAndRootEffects()
        {
            SerializedObject serialized = new SerializedObject(asset);
            serialized.FindProperty("abilityTargeting").enumValueIndex = (int)AbilityTargeting.MostHurtAlly;
            SerializedProperty effects = serialized.FindProperty("abilityEffects");
            effects.arraySize = 1;
            SetEffect(effects.GetArrayElementAtIndex(0), AbilityEffectKind.Heal, DamageType.Physical, 100, 0);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AbilityEffect heal = asset.ToDefinition().Ability.Effects[0];

            Assert.AreEqual(AbilityEffectKind.Heal, heal.Kind);
            Assert.AreEqual(100, heal.Amount);

            serialized.FindProperty("abilityTargeting").enumValueIndex = (int)AbilityTargeting.CurrentTarget;
            SetEffect(effects.GetArrayElementAtIndex(0), AbilityEffectKind.Root, DamageType.Physical, 40, 0);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AbilityEffect root = asset.ToDefinition().Ability.Effects[0];

            Assert.AreEqual(AbilityEffectKind.Root, root.Kind);
            Assert.AreEqual(40, root.Amount);
        }

        private static void SetEffect(SerializedProperty effect, AbilityEffectKind kind, DamageType damageType, int amount, int radius)
        {
            effect.FindPropertyRelative("kind").enumValueIndex = (int)kind;
            effect.FindPropertyRelative("damageType").enumValueIndex = (int)damageType;
            effect.FindPropertyRelative("amount").intValue = amount;
            effect.FindPropertyRelative("radius").intValue = radius;
        }

        [Test]
        public void ACharacterPortraitShowsInItsOwnColours()
        {
            var texture = new Texture2D(4, 4);
            Sprite portrait = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            SerializedObject serialized = new SerializedObject(asset);
            serialized.FindProperty("portraitSprite").objectReferenceValue = portrait;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(Color.white, asset.IconTint(Color.blue));

            Object.DestroyImmediate(portrait);
            Object.DestroyImmediate(texture);
        }

        [Test]
        public void APlainShapeTakesTheTeamColour()
        {
            Assert.AreEqual(Color.blue, asset.IconTint(Color.blue));
        }
    }
}
