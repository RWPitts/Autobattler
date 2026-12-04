using System.Collections.Generic;
using System.IO;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks the Temp_TestBattle matchup and the pieces the battle screen builds on.</summary>
    public class TestBattleTests
    {
        private const string SETUP_PATH = "Assets/Data/Battles/Temp_TestBattle.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        private BattleSetup setup;

        [SetUp]
        public void LoadSetup()
        {
            setup = AssetDatabase.LoadAssetAtPath<BattleSetup>(SETUP_PATH);
            Assert.IsNotNull(setup, "Missing " + SETUP_PATH);
        }

        [Test]
        public void SimulatesWithoutErrorsAndEndsTheFight()
        {
            BattleResult result = setup.Simulate();

            Assert.Greater(result.Events.Count, 0);
            Assert.AreEqual(BattleEventType.FightEnded, result.Events[result.Events.Count - 1].Type);
        }

        [Test]
        public void IsFiveVersusFiveUsingAllFiveUnitTypes()
        {
            BattleResult result = setup.Simulate();

            Assert.AreEqual(10, result.Units.Count);
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (UnitFinalState unit in result.Units)
            {
                names.Add(unit.Definition.Name);
            }

            Assert.AreEqual(5, names.Count);
        }

        [Test]
        public void PlacementsAreInUnitIdOrder()
        {
            BattleResult result = setup.Simulate();
            var placements = setup.GetPlacementsInIdOrder();

            Assert.AreEqual(result.Units.Count, placements.Count);
            for (int i = 0; i < placements.Count; i++)
            {
                Assert.AreEqual(placements[i].Unit.NameKey, result.Units[i].Definition.Name);
                Assert.AreEqual(placements[i].Cell.Row < SimulationRules.ROWS_PER_TEAM ? Team.TeamA : Team.TeamB, result.Units[i].Team);
            }
        }

        [Test]
        public void ReplayedHpAndManaMatchTheSimulationsFinalStates()
        {
            BattleResult result = setup.Simulate();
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
                if (result.Units[i].Definition.Ability != null)
                {
                    Assert.AreEqual(result.Units[i].Mana, states[i].Mana, "Mana of unit " + i);
                }
            }
        }

        [Test]
        public void EveryUnitAndAbilityNameHasText()
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));

            foreach (PlacementEntry placement in setup.GetPlacementsInIdOrder())
            {
                UnitDefinition definition = placement.Unit.ToDefinition();
                Assert.IsFalse(table.Get(definition.Name, "en").StartsWith("#"), "No text for " + definition.Name);
                if (definition.Ability != null)
                {
                    Assert.IsFalse(table.Get(definition.Ability.Name, "en").StartsWith("#"), "No text for " + definition.Ability.Name);
                }
            }
        }

        [Test]
        public void SpeedButtonLabelsHaveText()
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));

            foreach (string key in new[] { "speed.1x", "speed.2x", "speed.4x" })
            {
                Assert.IsFalse(table.Get(key, "en").StartsWith("#"), "No text for " + key);
            }
        }

        [Test]
        public void TheFightShowsAStunAndARoot()
        {
            BattleResult result = setup.Simulate();

            var statuses = new HashSet<StatusKind>();
            foreach (BattleEvent battleEvent in result.Events)
            {
                if (battleEvent.Type == BattleEventType.StatusApplied)
                {
                    statuses.Add(battleEvent.Status);
                }
            }

            Assert.IsTrue(statuses.Contains(StatusKind.Stun), "No stun in the fight.");
            Assert.IsTrue(statuses.Contains(StatusKind.Root), "No root in the fight.");
        }

        [Test]
        public void ResultScreenTextsHaveText()
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            string[] keys =
            {
                "result.victory", "result.defeat", "battle.sudden_death", "replay.button", "recap.team_a", "recap.team_b",
                "recap.column.unit", "recap.column.damage_dealt", "recap.column.damage_taken", "recap.column.healing_done",
                "recap.column.died_at", "recap.survived", "recap.seconds_format"
            };

            foreach (string key in keys)
            {
                Assert.IsFalse(table.Get(key, "en").StartsWith("#"), "No text for " + key);
            }
        }

        [Test]
        public void BoardLayoutCentresTheBoardWithTeamAOnTheLeft()
        {
            Assert.AreEqual(new Vector3(-2.5f, 2.25f, 0f), BoardLayout.CellToWorld(new Cell(0, 0)));
            Assert.AreEqual(new Vector3(2.5f, -2.25f, 0f), BoardLayout.CellToWorld(new Cell(6, 5)));
        }
    }
}
