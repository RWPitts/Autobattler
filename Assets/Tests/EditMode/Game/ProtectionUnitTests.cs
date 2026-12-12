using System.IO;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>The six protection units as data: their moves, their lines on the card, and a fight with all of them replayed through the display state.</summary>
    public class ProtectionUnitTests
    {
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        private UnitCatalogAsset catalog;
        private GameTextTable table;

        [SetUp]
        public void Load()
        {
            catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
        }

        private UnitDefinition Unit(string name)
        {
            return catalog.DefinitionOf("unit." + name + ".name");
        }

        private string CardLine(string name, int rank = 1)
        {
            return AbilitySummary.Build(Unit(name), rank, key => table.Get(key, "en"));
        }

        [Test]
        public void EachNewUnitHasItsMove()
        {
            Assert.That(Unit("shieldbearer").Passive, Is.EqualTo(UnitPassive.Guard));
            Assert.That(Unit("high_priest").Passive, Is.EqualTo(UnitPassive.DeathWard));
            Assert.That(Unit("bramblekin").Passive, Is.EqualTo(UnitPassive.Thorns));
            Assert.That(Unit("berserker").Passive, Is.EqualTo(UnitPassive.Rage));
            Assert.That(Unit("templar").Ability.Targeting, Is.EqualTo(AbilityTargeting.SelfAndAdjacentAllies));
            Assert.That(Unit("templar").Ability.Effects[0].Kind, Is.EqualTo(AbilityEffectKind.Shield));
            Assert.That(Unit("acolyte").Ability.Targeting, Is.EqualTo(AbilityTargeting.MostHurtAlly));
            Assert.That(Unit("acolyte").Ability.Effects[0].Kind, Is.EqualTo(AbilityEffectKind.Shield));
        }

        [Test]
        public void TheTemplarAndTheHighPriestResistMagic()
        {
            Assert.That(Unit("templar").MagicResist, Is.GreaterThanOrEqualTo(40));
            Assert.That(Unit("high_priest").MagicResist, Is.GreaterThanOrEqualTo(40));
        }

        [Test]
        public void TheRootcallerJoinsInActOne()
        {
            Assert.That(catalog.Get("unit.rootcaller.name").FirstAct, Is.EqualTo(1));
        }

        [Test]
        public void EveryMoveShowsInOneLineWithItsNumbers()
        {
            Assert.That(CardLine("shieldbearer"), Is.EqualTo("Takes half the damage aimed at the ally behind it in its lane."));
            Assert.That(CardLine("berserker"), Is.EqualTo("Below half HP, attacks twice as fast and heals 25% of its damage."));
            Assert.That(CardLine("bramblekin"), Does.StartWith("Melee attackers take ").And.EndWith(" damage every time they hit it."));
            Assert.That(CardLine("high_priest"), Does.Contain("Once a fight").And.Contain("healed for"));
            Assert.That(CardLine("templar"), Does.Contain("shield itself and every ally next to it for"));
            Assert.That(CardLine("acolyte"), Does.Contain("shield the most-hurt ally for"));
            Assert.That(table.Get(AbilitySummary.MoveNameKey(Unit("templar")), "en"), Is.EqualTo("Sanctuary"));
            Assert.That(table.Get(AbilitySummary.MoveNameKey(Unit("acolyte")), "en"), Is.EqualTo("Blessing"));
        }

        [Test]
        public void AMovesNumberScalesWithRank()
        {
            string rankOne = CardLine("bramblekin");
            string rankFive = CardLine("bramblekin", 5);

            Assert.That(rankFive, Is.Not.EqualTo(rankOne));
            Assert.That(rankFive, Does.Contain(SimulationRules.ScaleByRank(Unit("bramblekin").PassiveAmount, 5).ToString()));
        }

        [Test]
        public void AFightWithEveryNewUnitReplaysToTheSimulationsFinalHp()
        {
            var teamA = new TeamSetup(new[]
            {
                new UnitPlacement(Unit("shieldbearer"), 2, new Cell(3, 2)),
                new UnitPlacement(Unit("acolyte"), 2, new Cell(3, 1)),
                new UnitPlacement(Unit("high_priest"), 2, new Cell(2, 1)),
                new UnitPlacement(Unit("berserker"), 2, new Cell(4, 2)),
            });
            var teamB = new TeamSetup(new[]
            {
                new UnitPlacement(Unit("pyromancer"), 3, new Cell(3, 4)),
                new UnitPlacement(Unit("bramblekin"), 2, new Cell(3, 3)),
                new UnitPlacement(Unit("templar"), 2, new Cell(4, 3)),
                new UnitPlacement(Unit("backstabber"), 3, new Cell(2, 3)),
            });

            BattleResult result = BattleEngine.Simulate(7, teamA, teamB);
            var states = new UnitDisplayState[result.Units.Count];
            for (int i = 0; i < states.Length; i++)
            {
                UnitDefinition definition = result.Units[i].Definition;
                states[i] = new UnitDisplayState(result.Units[i].MaxHp, definition.Ability != null ? definition.MaxMana : 0);
            }

            foreach (BattleEvent battleEvent in result.Events)
            {
                if (battleEvent.UnitId != BattleEvent.NO_UNIT)
                {
                    states[battleEvent.UnitId].Apply(battleEvent);
                }
            }

            for (int i = 0; i < states.Length; i++)
            {
                Assert.AreEqual(result.Units[i].Hp, states[i].Hp, "HP of unit " + i);
            }
        }
    }
}
