using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>The six shape and debuff units as data: their class, cost and move, their lines on the card, their looks, and a fight with all of them replayed through the display state.</summary>
    public class ShapeUnitTests
    {
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const string LIBRARY_PATH = "Assets/Data/Effects/EffectLibrary.asset";
        private const string CONTENT_PATH = "Assets/Data/Run/Temp_RunContent.asset";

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

        [TestCase("frostcaller", UnitClass.Wizard, 4)]
        [TestCase("stormcaller", UnitClass.Wizard, 7)]
        [TestCase("longbow", UnitClass.Ranger, 7)]
        [TestCase("sharpshooter", UnitClass.Ranger, 1)]
        [TestCase("hexer", UnitClass.Warlock, 1)]
        [TestCase("plaguebringer", UnitClass.Warlock, 7)]
        public void EachUnitHasItsClassAndFirstAct(string name, UnitClass unitClass, int firstAct)
        {
            UnitAsset entry = catalog.Get("unit." + name + ".name");

            Assert.That(entry.UnitClass, Is.EqualTo(unitClass));
            Assert.That(entry.FirstAct, Is.EqualTo(firstAct));
            Assert.That(table.Get("unit." + name + ".name", "en"), Is.Not.StartWith("#"), "the unit has a name in Text.csv");
        }

        [Test]
        public void EachUnitHasItsMove()
        {
            Assert.That(Unit("frostcaller").Passive, Is.EqualTo(UnitPassive.RimBurst));
            Assert.That(Unit("sharpshooter").Passive, Is.EqualTo(UnitPassive.Deadeye));

            AbilityEffect bolt = Unit("stormcaller").Ability.Effects.Single();
            Assert.That((bolt.Kind, bolt.Area, bolt.DamageType), Is.EqualTo((AbilityEffectKind.Damage, AbilityArea.Lane, DamageType.Magic)));

            AbilityEffect volley = Unit("longbow").Ability.Effects.Single();
            Assert.That((volley.Kind, volley.Area, volley.DamageType), Is.EqualTo((AbilityEffectKind.Damage, AbilityArea.Row, DamageType.Physical)));

            AbilityEffect hex = Unit("hexer").Ability.Effects.Single();
            Assert.That((hex.Kind, hex.Amount), Is.EqualTo((AbilityEffectKind.Hex, 100)));

            AbilityEffect blight = Unit("plaguebringer").Ability.Effects.Single();
            Assert.That((blight.Kind, blight.Radius), Is.EqualTo((AbilityEffectKind.Poison, 1)));

            Assert.That(new[] { "stormcaller", "longbow", "hexer", "plaguebringer" }.All(u => Unit(u).Ability.Targeting == AbilityTargeting.CurrentTarget), Is.True);
        }

        [Test]
        public void TheSharpshooterShootsFromFarEnoughToReachPastTheFrontRow()
        {
            Assert.That(Unit("sharpshooter").AttackRange, Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void EveryMoveShowsInOneLineWithItsNumbers()
        {
            Assert.That(CardLine("frostcaller"), Does.Contain("freezes every adjacent enemy for 1.5 s"));
            Assert.That(CardLine("sharpshooter"), Does.Contain("lowest-HP enemy in range").And.Contain("30% HP"));
            Assert.That(CardLine("stormcaller"), Does.Contain("magic damage to every enemy in the target's lane"));
            Assert.That(CardLine("longbow"), Does.Contain("physical damage to every enemy in the target's row"));
            Assert.That(CardLine("hexer"), Does.Contain("halve the target's armor and magic resist for 5 s"));
            Assert.That(CardLine("plaguebringer"), Does.Contain("magic damage every 1 s for 4 s").And.Contain("half healing"));
            foreach (string name in new[] { "stormcaller", "longbow", "hexer", "plaguebringer", "frostcaller", "sharpshooter" })
            {
                Assert.That(table.Get(AbilitySummary.MoveNameKey(Unit(name)), "en"), Is.Not.StartWith("#"), name + " names its move");
            }

            Assert.That(table.Get(AbilitySummary.MoveNameKey(Unit("stormcaller")), "en"), Is.EqualTo("Lightning Bolt"));
            Assert.That(table.Get(AbilitySummary.MoveNameKey(Unit("plaguebringer")), "en"), Is.EqualTo("Blight"));
        }

        [Test]
        public void ABoltsAndAPulsesNumberScalesWithRank()
        {
            Assert.That(CardLine("stormcaller", 5), Is.Not.EqualTo(CardLine("stormcaller")));
            Assert.That(CardLine("plaguebringer", 5), Is.Not.EqualTo(CardLine("plaguebringer")));
            Assert.That(CardLine("hexer", 5), Is.EqualTo(CardLine("hexer")), "a hex lasts the same at any rank");
        }

        [Test]
        public void EveryNewStatusAndMoveHasAnEntryInTheEffectLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<EffectLibrary>(LIBRARY_PATH);

            foreach (string name in new[] { EffectNames.FREEZE, EffectNames.RIME_BURST, EffectNames.HEX, EffectNames.POISON_PULSE, EffectNames.EXECUTE })
            {
                Assert.IsTrue(library.Contains(name), name);
            }

            Assert.That(catalog.Get("unit.stormcaller.name").FirstAct, Is.EqualTo(7));
        }

        [Test]
        public void TheWardedGroupIsBuiltFromHighMagicResistUnits()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            EnemyGroup warded = content.Groups.BuildCatalog().Groups.Single(group => group.Threat == EnemyThreat.Warded);

            var resists = warded.Placements.Select(placement => content.Units.DefinitionOf(placement.UnitId).MagicResist).ToList();

            Assert.That(resists.Count(resist => resist >= 40), Is.GreaterThanOrEqualTo(3), "a warded core carries it");
        }

        [Test]
        public void TheNewMovesSharpenTheGroupsThatTeachThem()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            EnemyGroupCatalog groups = content.Groups.BuildCatalog();

            var bunchedGroups = groups.Groups.Where(group => group.Threat == EnemyThreat.PunishesBunched).ToList();
            Assert.That(bunchedGroups, Is.Not.Empty);
            foreach (EnemyGroup group in bunchedGroups)
            {
                Assert.That(group.Placements.Any(p => HitsAnArea(content.Units.DefinitionOf(p.UnitId))), Is.True, group.Id + " has an area hitter");
            }

            Assert.That(groups.Groups.Any(group => group.Threat == EnemyThreat.DivesBackLine && group.Placements.Any(p => p.UnitId == "unit.sharpshooter.name")), Is.True,
                "a group that dives the back line has a Sharpshooter to hunt the weakest unit");
        }

        /// <summary>True when its move hits more than one cell: a lane, a row, or a radius of 1 or more.</summary>
        private static bool HitsAnArea(UnitDefinition unit)
        {
            return unit.Ability != null && unit.Ability.Effects.Any(effect => effect.Area == AbilityArea.Lane || effect.Area == AbilityArea.Row || effect.Radius >= 1);
        }

        [Test]
        public void AFightWithEveryNewUnitReplaysToTheSimulationsFinalHp()
        {
            var teamA = new TeamSetup(new[]
            {
                new UnitPlacement(Unit("frostcaller"), 2, new Cell(3, 2)),
                new UnitPlacement(Unit("stormcaller"), 2, new Cell(3, 1)),
                new UnitPlacement(Unit("sharpshooter"), 2, new Cell(2, 0)),
                new UnitPlacement(Unit("plaguebringer"), 2, new Cell(4, 1)),
            });
            var teamB = new TeamSetup(new[]
            {
                new UnitPlacement(Unit("hexer"), 2, new Cell(3, 4)),
                new UnitPlacement(Unit("longbow"), 3, new Cell(3, 5)),
                new UnitPlacement(Unit("templar"), 2, new Cell(3, 3)),
                new UnitPlacement(Unit("marauder"), 3, new Cell(2, 3)),
                new UnitPlacement(Unit("acolyte"), 2, new Cell(4, 4)),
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

            Assert.That(result.Events.Any(e => e.Type == BattleEventType.PoisonApplied), Is.True, "the fight shows a poison");
            for (int i = 0; i < states.Length; i++)
            {
                Assert.AreEqual(result.Units[i].Hp, states[i].Hp, "HP of unit " + i);
                Assert.AreEqual(result.Units[i].Mana, states[i].Mana, "mana of unit " + i + ": a poison pulse gives none");
            }
        }
    }
}
