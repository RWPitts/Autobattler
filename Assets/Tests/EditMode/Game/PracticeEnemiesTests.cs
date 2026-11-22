using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>Checks the Temp_PracticeEnemies asset: four teams that get stronger round by round, and the last one repeating.</summary>
    public class PracticeEnemiesTests
    {
        private const string ENEMIES_PATH = "Assets/Data/Practice/Temp_PracticeEnemies.asset";
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";

        private PracticeEnemies enemies;

        [SetUp]
        public void LoadEnemies()
        {
            enemies = AssetDatabase.LoadAssetAtPath<PracticeEnemies>(ENEMIES_PATH);
            Assert.IsNotNull(enemies, "Missing " + ENEMIES_PATH);
        }

        [Test]
        public void HasFourTeams()
        {
            Assert.AreEqual(4, enemies.Count);
        }

        [Test]
        public void EachTeamHasMoreUnitsThanTheLast()
        {
            for (int round = 2; round <= enemies.Count; round++)
            {
                Assert.Greater(enemies.TeamForRound(round).Placements.Count, enemies.TeamForRound(round - 1).Placements.Count, "round " + round);
            }
        }

        [Test]
        public void OnlyTheLastTeamHasTwoStarUnits()
        {
            for (int round = 1; round <= enemies.Count; round++)
            {
                bool hasTwoStar = false;
                foreach (PlacementEntry placement in enemies.TeamForRound(round).Placements)
                {
                    hasTwoStar |= placement.StarLevel == 2;
                }

                Assert.AreEqual(round == enemies.Count, hasTwoStar, "round " + round);
            }
        }

        [Test]
        public void EveryUnitStandsInTheEnemyHalfOnItsOwnCell()
        {
            for (int round = 1; round <= enemies.Count; round++)
            {
                var cells = new HashSet<Cell>();
                foreach (PlacementEntry placement in enemies.TeamForRound(round).Placements)
                {
                    Assert.GreaterOrEqual(placement.Cell.Row, SimulationRules.ROWS_PER_TEAM, "round " + round);
                    Assert.IsTrue(cells.Add(placement.Cell), "Two units share a cell in round " + round);
                }
            }
        }

        [Test]
        public void TheLastTeamRepeatsAfterTheFourthRound()
        {
            Assert.AreSame(enemies.TeamForRound(4), enemies.TeamForRound(5));
            Assert.AreSame(enemies.TeamForRound(4), enemies.TeamForRound(40));
        }

        [Test]
        public void RoundsStartAtOne()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => enemies.TeamForRound(0));
        }

        [Test]
        public void EveryTeamFightsWithoutErrors()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            var player = new TeamSetup(new[] { new UnitPlacement(catalog.DefinitionOf("unit.temp_paladin.name"), 1, new Cell(3, 2)) });

            for (int round = 1; round <= enemies.Count; round++)
            {
                BattleResult result = BattleEngine.Simulate(round, player, enemies.TeamForRound(round).ToTeamSetup());

                Assert.AreEqual(BattleEventType.FightEnded, result.Events[result.Events.Count - 1].Type, "round " + round);
            }
        }
    }
}
