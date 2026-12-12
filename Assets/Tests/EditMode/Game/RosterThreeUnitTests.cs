using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>The Raider, the Grove Keeper with its treant, and the Cutpurse as data: their moves, their card lines, the treant kept out of the catalog, and a fight with all of them.</summary>
    public class RosterThreeUnitTests
    {
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string TREANT_PATH = "Assets/Data/Summons/Temp_Treant.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const string TREANT_ID = "unit.treant.name";

        private UnitCatalogAsset catalog;
        private UnitAsset treantAsset;
        private GameTextTable table;

        [SetUp]
        public void Load()
        {
            catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            treantAsset = AssetDatabase.LoadAssetAtPath<UnitAsset>(TREANT_PATH);
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            Assert.IsNotNull(treantAsset, "Missing " + TREANT_PATH);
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
        public void EachNewUnitHasItsMoveClassAndFirstAct()
        {
            Assert.That(Unit("raider").Passive, Is.EqualTo(UnitPassive.Flank));
            Assert.That(Unit("cutpurse").Passive, Is.EqualTo(UnitPassive.Pickpocket));
            Assert.That(Unit("cutpurse").Ability, Is.Null);
            Assert.That(Unit("grove_keeper").Ability.Targeting, Is.EqualTo(AbilityTargeting.Self));
            Assert.That(Unit("grove_keeper").Ability.Effects[0].Kind, Is.EqualTo(AbilityEffectKind.Summon));

            Assert.That(catalog.Get("unit.raider.name").FirstAct, Is.EqualTo(7));
            Assert.That(catalog.Get("unit.cutpurse.name").FirstAct, Is.EqualTo(1));
            Assert.That(catalog.Get("unit.grove_keeper.name").FirstAct, Is.EqualTo(7));
            Assert.That((UnitClass)Unit("raider").ClassId, Is.EqualTo(UnitClass.Barbarian));
            Assert.That((UnitClass)Unit("cutpurse").ClassId, Is.EqualTo(UnitClass.Rogue));
            Assert.That((UnitClass)Unit("grove_keeper").ClassId, Is.EqualTo(UnitClass.Druid));
        }

        [Test]
        public void TheRaiderWalksFastEnoughForAThreeTimesFasterChargeToBeWholeTicks()
        {
            Assert.That(Unit("raider").MoveInterval, Is.GreaterThanOrEqualTo(SimulationRules.FLANK_SPEED_FACTOR));
            Assert.That(Unit("raider").AttackRange, Is.EqualTo(1), "a melee unit");
        }

        [Test]
        public void TheTreantIsABattleOnlyBlockerOutsideTheCatalog()
        {
            UnitDefinition treant = treantAsset.ToDefinition();

            Assert.That(catalog.BuildCatalog().Entries.Any(entry => entry.Id == TREANT_ID), Is.False, "never in the shop, the bench or a save");
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => catalog.Get(TREANT_ID));
            Assert.That(treant.Name, Is.EqualTo(TREANT_ID));
            Assert.That(treant.AttackRange, Is.EqualTo(1), "a melee blocker");
            Assert.That(treant.Ability, Is.Null);
            Assert.That(treant.Passive, Is.EqualTo(UnitPassive.None));
            Assert.That(treant.MaxHp, Is.GreaterThanOrEqualTo(400), "high HP");
            Assert.That(treant.Armor, Is.GreaterThanOrEqualTo(20), "and armor");
            Assert.That(treant.AttackDamage, Is.LessThanOrEqualTo(15), "but little damage");
            Assert.That(table.Get(TREANT_ID, "en"), Does.Not.StartWith("#"));
        }

        [Test]
        public void TheKeepersSummonIsTheTreantAssetAndItsLookTravelsWithTheKeeper()
        {
            UnitAsset keeper = catalog.Get("unit.grove_keeper.name");

            Assert.That(keeper.SummonedUnit, Is.SameAs(treantAsset));
            Assert.That(keeper.ToDefinition().Ability.Effects[0].Summoned.Name, Is.EqualTo(TREANT_ID));
            Assert.That(catalog.Get("unit.raider.name").SummonedUnit, Is.Null);
            Assert.That(treantAsset.BodySprite, Is.Not.Null, "a placeholder shape of its own");
            Assert.That(treantAsset.BodySprite, Is.Not.SameAs(keeper.BodySprite));
        }

        [Test]
        public void TheCardLinesNameWhatEachMoveDoes()
        {
            UnitDefinition treant = treantAsset.ToDefinition();

            Assert.That(CardLine("raider"), Does.Contain("edge lane"));
            Assert.That(CardLine("cutpurse"), Does.Contain("gold"));
            Assert.That(CardLine("grove_keeper"), Does.Contain("treant").And.Contain(treant.MaxHp.ToString()));
            Assert.That(CardLine("grove_keeper", 3), Does.Contain(SimulationRules.ScaleByRank(treant.MaxHp, 3).ToString()), "the treant grows with the Keeper's rank");
            Assert.That(table.Get("result.pickpocket", "en"), Does.Contain("{0}").And.Contain("Pickpocket"));
        }

        [Test]
        public void AFightWithAllThreeReplaysThroughTheDisplayStateToTheSimulationsFinalHp()
        {
            var teamA = new TeamSetup(new[]
            {
                new UnitPlacement(Unit("raider"), 2, new Cell(1, 1)),
                new UnitPlacement(Unit("cutpurse"), 2, new Cell(3, 2)),
                new UnitPlacement(Unit("grove_keeper"), 2, new Cell(3, 0)),
                new UnitPlacement(Unit("shieldbearer"), 2, new Cell(4, 2)),
            });
            var teamB = new TeamSetup(new[]
            {
                new UnitPlacement(Unit("marauder"), 3, new Cell(3, 3)),
                new UnitPlacement(Unit("hexer"), 2, new Cell(3, 5)),
                new UnitPlacement(Unit("templar"), 2, new Cell(2, 3)),
                new UnitPlacement(Unit("acolyte"), 2, new Cell(4, 4)),
            });

            BattleResult result = BattleEngine.Simulate(11, teamA, teamB);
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

            Assert.That(result.Events.Any(e => e.Type == BattleEventType.ChargeStarted), Is.True, "the Raider charged");
            Assert.That(result.Events.Any(e => e.Type == BattleEventType.Summoned), Is.True, "the Keeper grew a treant");
            for (int i = 0; i < states.Length; i++)
            {
                Assert.AreEqual(result.Units[i].Hp, states[i].Hp, "HP of unit " + i);
                Assert.AreEqual(result.Units[i].Mana, states[i].Mana, "mana of unit " + i);
            }
        }

        [Test]
        public void TheRecapOfAFightWithTreantsHasARowForEveryPlacedUnitOnly()
        {
            var teamA = new TeamSetup(new[] { new UnitPlacement(Unit("grove_keeper"), 1, new Cell(3, 0)), new UnitPlacement(Unit("shieldbearer"), 1, new Cell(3, 2)) });
            var teamB = new TeamSetup(new[] { new UnitPlacement(Unit("marauder"), 2, new Cell(3, 3)), new UnitPlacement(Unit("longbow"), 2, new Cell(3, 5)) });

            BattleResult result = BattleEngine.Simulate(2, teamA, teamB);
            FightRecap recap = FightRecap.Build(result);

            Assert.That(result.Units.Count(unit => unit.IsSummoned), Is.GreaterThan(0));
            Assert.That(recap.TeamA.Count, Is.EqualTo(2));
            Assert.That(recap.TeamB.Count, Is.EqualTo(2));
        }
    }
}
