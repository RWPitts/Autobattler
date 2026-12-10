using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>Checks the Phase 4b placeholder content: the assets convert to the run rules' catalogs, and the groups and events are what the plan asked for.</summary>
    public class RunContentTests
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
        public void TheAssetsConvertToTheRunRulesCatalogs()
        {
            Assert.AreEqual(24, content.Units.Entries.Count);
            Assert.AreEqual(14, content.Groups.Groups.Count);
            Assert.AreEqual(5, content.Events.Events.Count);
        }

        [Test]
        public void MirrorbladeIsAnAbilityPieceThatElitesAndTheMerchantCanOffer()
        {
            // Elite picks and the merchant draw their ability pieces from every ability piece in the run's gear (OfferRoller).
            Assert.That(content.Gear.OfKind(GearKind.Ability).Exists(entry => entry.Id == "gear.mirrorblade.name"), Is.True);
        }

        [Test]
        public void ThereAreThreeNormalGroupsInEachStage()
        {
            foreach (GroupStage stage in Enum.GetValues(typeof(GroupStage)))
            {
                Assert.AreEqual(3, content.Groups.NormalGroups(stage).Count, stage.ToString());
            }
        }

        [Test]
        public void ThereAreTwoElitesInTheEarlyPoolTwoInTheLatePoolAndOneBoss()
        {
            Assert.AreEqual(2, content.Groups.EliteGroups(GroupStage.Early).Count);
            Assert.AreEqual(2, content.Groups.EliteGroups(GroupStage.Late).Count);
            Assert.AreEqual(1, content.Groups.BossGroups().Count);
        }

        [Test]
        public void EveryGroupKeepsToTheRankAndUnitCountLimitsOnEveryFloorOfItsStage()
        {
            foreach (EnemyGroup group in content.Groups.Groups)
            {
                Assert.That(EnemyLimits.Violations(group), Is.Empty, group.Id);
            }
        }

        [Test]
        public void EveryNormalAndEliteGroupStartsWithTwoOrMoreUnitsOnItsFirstFloor()
        {
            foreach (EnemyGroup group in content.Groups.Groups)
            {
                Assert.That(group.PlacementsOn(group.FirstFloor).Count, Is.GreaterThanOrEqualTo(2), group.Id);
            }
        }

        [Test]
        public void TheTeamTheScreensShowOnAFloorHasTheRanksTheFightUsesThere()
        {
            foreach (EnemyGroup group in content.Groups.Groups)
            {
                EnemyGroupAsset groupAsset = asset.Groups.Get(group.Id);
                for (int floor = group.FirstFloor; floor <= group.LastFloor; floor++)
                {
                    EnemyTeam shown = groupAsset.TeamOnFloor(floor);
                    TeamSetup fought = group.BuildTeam(asset.Units.DefinitionOf, floor);
                    Assert.AreEqual(fought.Placements.Count, shown.Placements.Count, group.Id + " floor " + floor + " units");
                    for (int i = 0; i < fought.Placements.Count; i++)
                    {
                        Assert.AreEqual(fought.Placements[i].Rank, shown.Placements[i].Rank, group.Id + " floor " + floor + " unit " + i);
                    }
                }
            }
        }

        [Test]
        public void TheTeamTheScreensShowOnAFloorHoldsTheUnitsTheRunRulesField()
        {
            foreach (EnemyGroup group in content.Groups.Groups)
            {
                EnemyGroupAsset groupAsset = asset.Groups.Get(group.Id);
                for (int floor = group.FirstFloor; floor <= group.LastFloor; floor++)
                {
                    string[] shown = groupAsset.TeamOnFloor(floor).Placements.Select(entry => entry.Unit.NameKey).ToArray();
                    string[] fielded = group.PlacementsOn(floor).Select(placement => placement.UnitId).ToArray();
                    Assert.That(shown, Is.EqualTo(fielded), group.Id + " floor " + floor);
                    Assert.That(shown.Length, Is.LessThanOrEqualTo(RunRules.EnemyUnitLimit(group.Kind, RunRules.CURRENT_ACT)), group.Id + " floor " + floor);
                }
            }
        }

        [Test]
        public void EveryNormalAndEliteGroupGetsWiderOrHigherRankedWithinItsStage()
        {
            foreach (EnemyGroup group in content.Groups.Groups)
            {
                if (group.Kind == GroupKind.Boss)
                {
                    continue;
                }

                bool widens = group.PlacementsOn(group.LastFloor).Count > group.PlacementsOn(group.FirstFloor).Count;
                bool rises = group.Placements.Any(placement => group.RankAt(placement, group.LastFloor) > group.RankAt(placement, group.FirstFloor));
                Assert.That(widens || rises, Is.True, group.Id + " never gets harder within its stage");
            }
        }

        [Test]
        public void EveryEnemyIsAUnitOrMonsterOfTheCatalogStandingInTheEnemyHalf()
        {
            foreach (EnemyGroup group in content.Groups.Groups)
            {
                foreach (EnemyPlacement placement in group.Placements)
                {
                    Assert.DoesNotThrow(() => asset.Units.DefinitionOf(placement.UnitId), group.Id + ": " + placement.UnitId);
                    Assert.That(placement.Cell.Row, Is.InRange(SimulationRules.ROWS_PER_TEAM, SimulationRules.ROWS - 1), group.Id);
                }
            }
        }

        [Test]
        public void TheFourEventsHaveTwoOrThreeChoicesAndTheirTextExists()
        {
            foreach (EventDefinition definition in content.Events.Events)
            {
                Assert.That(definition.Choices.Count, Is.InRange(2, 3), definition.Id);
                AssertText(definition.TitleKey);
                AssertText(definition.TextKey);
                foreach (EventChoice choice in definition.Choices)
                {
                    AssertText(choice.TextKey);
                }
            }
        }

        [Test]
        public void TheEventsOfThePlanExist()
        {
            Assert.IsTrue(AnyChoice(choice => choice.HeartsChange == -2 && choice.UnitRank == 3), "spend 2 hearts, gain a random rank 3 unit");
            Assert.IsTrue(AnyChoice(choice => choice.GoldChange == -5 && HasXp(choice, 6)), "pay 5 gold for 6 XP");
            Assert.IsTrue(AnyChoice(choice => choice.GoldChange == 6 && choice.UnitRank == 0), "take 6 gold");
            Assert.IsTrue(AnyChoice(choice => choice.UnitRank == 1 && choice.GoldChange == 0), "take a random authored rank 1 unit");
        }

        [Test]
        public void EveryEventOffersAWayToTakeNothingOrASmallerGain()
        {
            foreach (EventDefinition definition in content.Events.Events)
            {
                bool hasQuietWay = false;
                foreach (EventChoice choice in definition.Choices)
                {
                    hasQuietWay |= choice.Effects.Count == 0 || (choice.HeartsChange >= 0 && choice.GoldChange >= 0);
                }

                Assert.IsTrue(hasQuietWay, definition.Id + " has no choice without a cost");
            }
        }

        [Test]
        public void RunsStartFromTheContentAndEndWithTheBossGroup()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                RunState run = RunState.Start(content, seed);
                Assert.AreEqual(RunRules.BOSS_FLOOR, run.Map.FloorCount, "seed " + seed);
                Assert.AreEqual(GroupKind.Boss, content.Groups.Find(run.Map.Boss.GroupId).Kind, "seed " + seed);
            }
        }

        [Test]
        public void EveryGroupAssetFindsItsTeamForThePreview()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                RunState run = RunState.Start(content, seed);
                for (int floor = 1; floor <= run.Map.FloorCount; floor++)
                {
                    foreach (MapStop stop in run.Map.Floor(floor))
                    {
                        if (stop.HasEnemy)
                        {
                            Assert.That(asset.Groups.Get(stop.GroupId).Team.Placements.Count, Is.GreaterThan(0), stop.Id.ToString());
                        }
                    }
                }
            }
        }

        private static bool HasXp(EventChoice choice, int amount)
        {
            foreach (EventEffect effect in choice.Effects)
            {
                if (effect.Kind == EventEffectKind.Xp && effect.Amount == amount)
                {
                    return true;
                }
            }

            return false;
        }

        private bool AnyChoice(Func<EventChoice, bool> matches)
        {
            var all = new List<EventChoice>();
            foreach (EventDefinition definition in content.Events.Events)
            {
                all.AddRange(definition.Choices);
            }

            return all.Exists(choice => matches(choice));
        }

        private void AssertText(string key)
        {
            Assert.IsFalse(table.Get(key, "en").StartsWith("#"), "Text.csv has no row " + key);
        }
    }
}
