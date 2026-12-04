using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>The monster enemies: kept out of the shop, all of the Monster class with one move at most, named in the text, and each used by a group.</summary>
    public class MonsterTests
    {
        private const string CONTENT_PATH = "Assets/Data/Run/Temp_RunContent.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        private RunContentAsset asset;
        private RunContent content;
        private GameTextTable table;

        [SetUp]
        public void LoadContent()
        {
            asset = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            Assert.IsNotNull(asset, "Missing " + CONTENT_PATH);
            content = asset.BuildContent();
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
        }

        [Test]
        public void ThereAreMonsters()
        {
            Assert.That(asset.Units.Monsters, Is.Not.Empty);
        }

        [Test]
        public void NoMonsterIsInTheShopCatalog()
        {
            UnitCatalog shop = asset.Units.BuildCatalog();

            foreach (UnitAsset monster in asset.Units.Monsters)
            {
                Assert.That(shop.Entries.Any(entry => entry.Id == monster.NameKey), Is.False, monster.name);
            }
        }

        [Test]
        public void EveryMonsterIsOfTheMonsterClass()
        {
            foreach (UnitAsset monster in asset.Units.Monsters)
            {
                Assert.That(monster.UnitClass, Is.EqualTo(UnitClass.Monster), monster.name);
            }
        }

        [Test]
        public void EveryMonsterHasOneMoveAtMost()
        {
            foreach (UnitAsset monster in asset.Units.Monsters)
            {
                UnitDefinition definition = monster.ToDefinition();
                int moves = (definition.Ability != null ? 1 : 0) + (definition.Passive != UnitPassive.None ? 1 : 0);
                Assert.That(moves, Is.LessThanOrEqualTo(1), monster.name);
            }
        }

        [Test]
        public void EveryMonsterHasItsNameAndMoveInTheText()
        {
            foreach (UnitAsset monster in asset.Units.Monsters)
            {
                Assert.That(table.Get(monster.NameKey, "en"), Does.Not.StartWith("#"), monster.name + " name");
                string moveKey = AbilitySummary.MoveNameKey(monster.ToDefinition());
                if (moveKey != null)
                {
                    Assert.That(table.Get(moveKey, "en"), Does.Not.StartWith("#"), monster.name + " move");
                }
            }
        }

        [Test]
        public void EveryMonsterHasAnAnimatedCharacterAndAPortrait()
        {
            foreach (UnitAsset monster in asset.Units.Monsters)
            {
                GameObject prefab = monster.Character.Prefab;
                Assert.IsNotNull(prefab, monster.name + " character");
                Animator animator = prefab.GetComponentInChildren<Animator>();
                Assert.IsNotNull(animator, monster.name + " animator");
                var controller = (AnimatorController)animator.runtimeAnimatorController;
                string[] states = controller.layers[0].stateMachine.states.Select(child => child.state.name).ToArray();
                Assert.That(states, Is.SupersetOf(new[] { "Idle", "Walk", "Attack" }), monster.name);
                Assert.That(states.Contains("Dead1") || states.Contains("Dead"), Is.True, monster.name + " death state");
                Assert.That(monster.IconTint(Color.red), Is.EqualTo(Color.white), monster.name + " portrait");
            }
        }

        [Test]
        public void EveryMonsterFightsInAtLeastOneGroup()
        {
            foreach (UnitAsset monster in asset.Units.Monsters)
            {
                bool used = content.Groups.Groups.Any(group => group.Placements.Any(placement => placement.UnitId == monster.NameKey));
                Assert.That(used, Is.True, monster.name + " is in no group");
            }
        }
    }
}
