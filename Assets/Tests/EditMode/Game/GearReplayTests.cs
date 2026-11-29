using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>A fight with mana gear and a burn, replayed through the display state, ends on the simulation's own HP and mana.</summary>
    public class GearReplayTests
    {
        private const string UNIT_CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string GEAR_CATALOG_PATH = "Assets/Data/Gear/GearCatalog.asset";

        [Test]
        public void AFightWithManaGearAndABurnReplaysToTheSimulationsFinalHpAndMana()
        {
            var units = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(UNIT_CATALOG_PATH);
            var gear = AssetDatabase.LoadAssetAtPath<GearCatalogAsset>(GEAR_CATALOG_PATH);
            UnitDefinition Unit(string name) => units.DefinitionOf("unit." + name + ".name");
            GearPiece Piece(string name) => gear.ToPiece("gear." + name + ".name", false);

            var wearerGear = new[] { Piece("mana_vial"), Piece("hexbound_tome"), Piece("kinship_band") };
            var teamA = new TeamSetup(new[]
            {
                new UnitPlacement(Unit("stormcaller"), 2, new Cell(3, 1), false, wearerGear),
                new UnitPlacement(Unit("frostcaller"), 2, new Cell(3, 2), false, new[] { Piece("mana_vial"), Piece("wardens_sigil"), Piece("emberheart_aegis") }),
                new UnitPlacement(Unit("sharpshooter"), 2, new Cell(2, 0)),
            });
            var teamB = new TeamSetup(new[]
            {
                new UnitPlacement(Unit("hexer"), 2, new Cell(3, 4)),
                new UnitPlacement(Unit("templar"), 2, new Cell(3, 3)),
                new UnitPlacement(Unit("acolyte"), 2, new Cell(4, 4)),
                new UnitPlacement(Unit("longbow"), 2, new Cell(3, 5)),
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

            Assert.That(result.Events.Any(e => e.Type == BattleEventType.ManaChanged && e.Tick == 0), Is.True, "the vials' starting mana is told");
            Assert.That(result.Events.Count(e => e.Type == BattleEventType.GearFired), Is.GreaterThan(1), "the tome and the band fire");
            Assert.That(result.Events.Any(e => e.Type == BattleEventType.ManaChanged && e.Tick > 0), Is.True, "gear changes mana mid-fight");
            Assert.That(result.Events.Any(e => e.Type == BattleEventType.Damaged && e.IsBurn), Is.True, "the Emberheart Aegis burns");
            for (int i = 0; i < states.Length; i++)
            {
                Assert.AreEqual(result.Units[i].Hp, states[i].Hp, "HP of unit " + i);
                Assert.AreEqual(result.Units[i].Mana, states[i].Mana, "mana of unit " + i);
            }
        }
    }
}
