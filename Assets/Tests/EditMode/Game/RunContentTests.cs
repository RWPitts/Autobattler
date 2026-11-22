using System;
using System.Collections.Generic;
using System.IO;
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
            Assert.AreEqual(8, content.Units.Entries.Count);
            Assert.AreEqual(13, content.Groups.Groups.Count);
            Assert.AreEqual(4, content.Events.Events.Count);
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
        public void ThereAreThreeElitesAndOneBoss()
        {
            Assert.AreEqual(3, content.Groups.EliteGroups().Count);
            Assert.AreEqual(1, content.Groups.BossGroups().Count);
        }

        [Test]
        public void EarlyGroupsAreTwoOrThreeOneStarUnits()
        {
            foreach (EnemyGroup group in content.Groups.NormalGroups(GroupStage.Early))
            {
                Assert.That(group.Placements.Count, Is.InRange(2, 3), group.Id);
                Assert.AreEqual(group.Placements.Count, CountStars(group, 1), group.Id);
            }
        }

        [Test]
        public void MidGroupsAreThreeToFiveUnitsWithSomeTwoStars()
        {
            foreach (EnemyGroup group in content.Groups.NormalGroups(GroupStage.Mid))
            {
                Assert.That(group.Placements.Count, Is.InRange(3, 5), group.Id);
                Assert.That(CountStars(group, 2), Is.GreaterThanOrEqualTo(1), group.Id);
                Assert.AreEqual(0, CountStars(group, 3), group.Id);
            }
        }

        [Test]
        public void LateGroupsAreFiveOrSixUnitsWithSeveralTwoStars()
        {
            foreach (EnemyGroup group in content.Groups.NormalGroups(GroupStage.Late))
            {
                Assert.That(group.Placements.Count, Is.InRange(5, 6), group.Id);
                Assert.That(CountStars(group, 2), Is.GreaterThanOrEqualTo(2), group.Id);
            }
        }

        [Test]
        public void TheBossIsSixOrSevenUnitsMostlyTwoStarsWithOneThreeStar()
        {
            EnemyGroup boss = content.Groups.BossGroups()[0];
            Assert.That(boss.Placements.Count, Is.InRange(6, 7));
            Assert.AreEqual(1, CountStars(boss, 3));
            Assert.Greater(CountStars(boss, 2) * 2, boss.Placements.Count);
        }

        [Test]
        public void ElitesAreClearlyStrongerThanEveryNormalGroupAndTheBossThanEveryElite()
        {
            int strongestNormal = 0;
            foreach (GroupStage stage in Enum.GetValues(typeof(GroupStage)))
            {
                foreach (EnemyGroup group in content.Groups.NormalGroups(stage))
                {
                    strongestNormal = Math.Max(strongestNormal, Power(group));
                }
            }

            int strongestElite = 0;
            foreach (EnemyGroup elite in content.Groups.EliteGroups())
            {
                Assert.Greater(Power(elite), strongestNormal, elite.Id);
                strongestElite = Math.Max(strongestElite, Power(elite));
            }

            Assert.Greater(Power(content.Groups.BossGroups()[0]), strongestElite);
        }

        [Test]
        public void StageGroupsGetStrongerStageByStage()
        {
            Assert.Greater(WeakestPower(GroupStage.Mid), StrongestPower(GroupStage.Early));
            Assert.Greater(WeakestPower(GroupStage.Late), StrongestPower(GroupStage.Mid));
        }

        [Test]
        public void EveryEnemyIsAUnitOfTheCatalogStandingInTheEnemyHalf()
        {
            foreach (EnemyGroup group in content.Groups.Groups)
            {
                foreach (EnemyPlacement placement in group.Placements)
                {
                    Assert.IsNotNull(content.Units.Find(placement.UnitId), group.Id + ": " + placement.UnitId);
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
            Assert.IsTrue(AnyChoice(choice => choice.LivesChange == -1 && choice.UnitStar == 2), "lose a life, gain a random 2-star unit");
            Assert.IsTrue(AnyChoice(choice => choice.GoldChange == -5 && HasXp(choice, 6)), "pay 5 gold for 6 XP");
            Assert.IsTrue(AnyChoice(choice => choice.GoldChange == 6 && choice.UnitStar == 0), "take 6 gold");
            Assert.IsTrue(AnyChoice(choice => choice.UnitStar == 1 && choice.GoldChange == 0), "take a random 1-star unit");
        }

        [Test]
        public void EveryEventOffersAWayToTakeNothingOrASmallerGain()
        {
            foreach (EventDefinition definition in content.Events.Events)
            {
                bool hasQuietWay = false;
                foreach (EventChoice choice in definition.Choices)
                {
                    hasQuietWay |= choice.Effects.Count == 0 || (choice.LivesChange >= 0 && choice.GoldChange >= 0);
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

        private int WeakestPower(GroupStage stage)
        {
            int weakest = int.MaxValue;
            foreach (EnemyGroup group in content.Groups.NormalGroups(stage))
            {
                weakest = Math.Min(weakest, Power(group));
            }

            return weakest;
        }

        private int StrongestPower(GroupStage stage)
        {
            int strongest = 0;
            foreach (EnemyGroup group in content.Groups.NormalGroups(stage))
            {
                strongest = Math.Max(strongest, Power(group));
            }

            return strongest;
        }

        /// <summary>A rough strength: the one-star copies a unit stands for (a 2-star is 3 copies, a 3-star 9).</summary>
        private static int Power(EnemyGroup group)
        {
            int power = 0;
            foreach (EnemyPlacement placement in group.Placements)
            {
                power += (int)Math.Pow(RunRules.MERGE_COPIES, placement.StarLevel - 1);
            }

            return power;
        }

        private static int CountStars(EnemyGroup group, int stars)
        {
            int count = 0;
            foreach (EnemyPlacement placement in group.Placements)
            {
                if (placement.StarLevel == stars)
                {
                    count++;
                }
            }

            return count;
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
