using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Autobattler.Run.Tests
{
    /// <summary>The Act map rules, checked by walking every path of the maps of 600 seeds.</summary>
    public class ActMapTests
    {
        private const int FIRST_SEED = -100;
        private const int SEED_COUNT = 600;

        private static readonly RunContent Content = RunTestContent.Create();

        private static IEnumerable<int> Seeds()
        {
            for (int seed = FIRST_SEED; seed < FIRST_SEED + SEED_COUNT; seed++)
            {
                yield return seed;
            }
        }

        private static ActMap MapFor(int seed)
        {
            return ActMapGenerator.Generate(seed, Content);
        }

        /// <summary>Runs a rule check on the map of every seed and fails with the seeds and problems it found.</summary>
        private static void AssertRuleHolds(Func<ActMap, List<string>> check)
        {
            var failures = new List<string>();
            foreach (int seed in Seeds())
            {
                List<string> problems = check(MapFor(seed));
                if (problems.Count > 0)
                {
                    failures.Add("seed " + seed + ": " + string.Join("; ", problems));
                }
            }

            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void GenerationSucceedsForEverySeed()
        {
            foreach (int seed in Seeds())
            {
                Assert.DoesNotThrow(() => MapFor(seed), "seed " + seed);
            }

            Assert.DoesNotThrow(() => MapFor(int.MinValue));
            Assert.DoesNotThrow(() => MapFor(int.MaxValue));
        }

        [Test]
        public void ThirteenFloorsHaveThreeOrFourStopsAndTheBossFloorOne()
        {
            AssertRuleHolds(MapProbe.FloorSizeProblems);
        }

        [Test]
        public void EveryStopLinksToOneOrTwoDifferentStopsOfTheNextFloor()
        {
            AssertRuleHolds(MapProbe.LinkProblems);
        }

        [Test]
        public void NoLinkClimbsOrDropsMoreThanOneRow()
        {
            AssertRuleHolds(MapProbe.LinkShiftProblems);
        }

        [TestCase(0, 3, 1, 3, true)]
        [TestCase(2, 3, 1, 3, true)]
        [TestCase(1, 4, 2, 4, true)]
        [TestCase(1, 4, 0, 3, true)]
        [TestCase(0, 3, 1, 4, true)]
        [TestCase(2, 4, 0, 4, false)]
        [TestCase(0, 4, 1, 3, false)]
        [TestCase(1, 4, 2, 3, false)]
        [TestCase(1, 3, 0, 4, false)]
        [TestCase(0, 4, 0, 1, true)]
        [TestCase(3, 4, 0, 1, true)]
        public void ALinkMayMoveAtMostOneRowOfAThreeStopFloor(int fromIndex, int fromSize, int toIndex, int toSize, bool allowed)
        {
            Assert.That(MapLinker.IsWithinOneRow(fromIndex, fromSize, toIndex, toSize), Is.EqualTo(allowed));
        }

        [Test]
        public void EveryStopIsReachableFromFloorOneAndLeadsToTheBoss()
        {
            AssertRuleHolds(MapProbe.ReachabilityProblems);
        }

        [Test]
        public void FloorsOneToThreeAreOnlyFights()
        {
            AssertRuleHolds(MapProbe.FightOnlyFloorProblems);
        }

        [Test]
        public void ElitesSitOnSingleStopsOfFloorsFourToTwelveNeverOnAWholeFloor()
        {
            AssertRuleHolds(MapProbe.EliteFloorProblems);
        }

        [Test]
        public void TheSafestPathMeetsExactlyOneEliteAndTheRiskiestThreeOrFour()
        {
            AssertRuleHolds(MapProbe.ElitePathProblems);
        }

        [Test]
        public void BothTargetsForTheRiskiestPathAreDrawn()
        {
            var riskiest = new HashSet<int>();
            foreach (int seed in Seeds())
            {
                riskiest.Add(MapProbe.ElitesOnPaths(MapFor(seed)).Most);
            }

            Assert.That(riskiest, Is.EquivalentTo(new[] { 3, 4 }));
        }

        [Test]
        public void ElitesAreScatteredOverEveryFloorFromFourToTwelve()
        {
            var floorsWithElites = new HashSet<int>();
            foreach (int seed in Seeds())
            {
                foreach (MapStop elite in StopsOf(MapFor(seed), StopType.Elite))
                {
                    floorsWithElites.Add(elite.Id.Floor);
                }
            }

            for (int floor = RunRules.ELITE_FIRST_FLOOR; floor <= RunRules.ELITE_LAST_FLOOR; floor++)
            {
                Assert.That(floorsWithElites, Does.Contain(floor), "no map had an elite on floor " + floor);
            }
        }

        [Test]
        public void AMapHasBetweenOneAndAHandfulOfElitesAndSomeFloorsHaveNone()
        {
            foreach (int seed in new[] { 1, 2, 3, 4, 5, 6, 7, 8 })
            {
                ActMap map = MapFor(seed);
                int elites = 0;
                int floorsWithElite = 0;
                for (int floor = RunRules.ELITE_FIRST_FLOOR; floor <= RunRules.ELITE_LAST_FLOOR; floor++)
                {
                    int onFloor = 0;
                    foreach (MapStop stop in map.Floor(floor))
                    {
                        onFloor += stop.Type == StopType.Elite ? 1 : 0;
                    }

                    elites += onFloor;
                    floorsWithElite += onFloor > 0 ? 1 : 0;
                }

                Assert.That(elites, Is.InRange(2, 14), "seed " + seed);
                Assert.That(floorsWithElite, Is.LessThan(RunRules.ELITE_LAST_FLOOR - RunRules.ELITE_FIRST_FLOOR + 1), "seed " + seed);
            }
        }

        [Test]
        public void EveryStopOfFloorFourCanReachAMerchantOnFloorsFiveToTen()
        {
            AssertRuleHolds(MapProbe.MerchantProblems);
        }

        [Test]
        public void FloorThirteenIsAllCamps()
        {
            AssertRuleHolds(MapProbe.CampFloorProblems);
        }

        [Test]
        public void FightsAreFortyToSixtyPercentOfTheStopsBeforeTheBoss()
        {
            AssertRuleHolds(MapProbe.FightShareProblems);
        }

        [Test]
        public void EveryStopTypeAppearsOnSomeMap()
        {
            var seen = new HashSet<StopType>();
            foreach (int seed in Seeds())
            {
                for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
                {
                    foreach (MapStop stop in MapFor(seed).Floor(floor))
                    {
                        seen.Add(stop.Type);
                    }
                }
            }

            Assert.That(seen, Is.EquivalentTo(Enum.GetValues(typeof(StopType))));
        }

        [Test]
        public void EnemyStopsHaveAGroupAndEventStopsAnEventAndNoOtherStopHasEither()
        {
            AssertRuleHolds(MapProbe.ContentProblems);
        }

        [Test]
        public void FightsDrawNormalGroupsOfTheirFloorsStage()
        {
            foreach (int seed in Seeds())
            {
                ActMap map = MapFor(seed);
                foreach (MapStop stop in StopsOf(map, StopType.Fight))
                {
                    EnemyGroup group = Content.Groups.Find(stop.GroupId);
                    Assert.That(group.Kind, Is.EqualTo(GroupKind.Normal), "seed " + seed + " " + stop.Id);
                    Assert.That(group.Stage, Is.EqualTo(RunRules.StageOfFloor(stop.Id.Floor)), "seed " + seed + " " + stop.Id);
                }
            }
        }

        [Test]
        public void ElitesDrawEliteGroupsAndTheBossDrawsTheBossGroup()
        {
            foreach (int seed in Seeds())
            {
                ActMap map = MapFor(seed);
                foreach (MapStop stop in StopsOf(map, StopType.Elite))
                {
                    Assert.That(Content.Groups.Find(stop.GroupId).Kind, Is.EqualTo(GroupKind.Elite), "seed " + seed + " " + stop.Id);
                }

                Assert.That(Content.Groups.Find(map.Boss.GroupId).Kind, Is.EqualTo(GroupKind.Boss), "seed " + seed);
            }
        }

        [Test]
        public void ElitesDrawFromTheEarlyPoolUpToFloorEightAndTheLatePoolAfter()
        {
            foreach (int seed in Seeds())
            {
                foreach (MapStop stop in StopsOf(MapFor(seed), StopType.Elite))
                {
                    EnemyGroup group = Content.Groups.Find(stop.GroupId);
                    Assert.That(group.Stage, Is.EqualTo(RunRules.EliteStageOfFloor(stop.Id.Floor)), "seed " + seed + " " + stop.Id);
                }
            }
        }

        [TestCase(1, GroupStage.Early)]
        [TestCase(4, GroupStage.Early)]
        [TestCase(5, GroupStage.Mid)]
        [TestCase(9, GroupStage.Mid)]
        [TestCase(10, GroupStage.Late)]
        [TestCase(13, GroupStage.Late)]
        public void StagesFollowTheFloorNumber(int floor, GroupStage stage)
        {
            Assert.That(RunRules.StageOfFloor(floor), Is.EqualTo(stage));
        }

        [Test]
        public void LinkedStopsDoNotShareAGroupWhenThePoolHasAnother()
        {
            foreach (int seed in Seeds())
            {
                ActMap map = MapFor(seed);
                for (int floor = 2; floor <= map.FloorCount; floor++)
                {
                    foreach (MapStop stop in map.Floor(floor))
                    {
                        if (stop.HasEnemy)
                        {
                            AssertAvoidsLinkedGroups(map, stop, seed);
                        }
                    }
                }
            }
        }

        [Test]
        public void EventStopsUseEveryEventBeforeAnyIsUsedAgain()
        {
            foreach (int seed in Seeds())
            {
                var drawn = new List<string>();
                ActMap map = MapFor(seed);
                for (int floor = 1; floor <= map.FloorCount; floor++)
                {
                    foreach (MapStop stop in map.Floor(floor))
                    {
                        if (stop.Type == StopType.Event)
                        {
                            drawn.Add(stop.EventId);
                        }
                    }
                }

                int size = Content.Events.Events.Count;
                for (int start = 0; start + size <= drawn.Count; start += size)
                {
                    var round = new HashSet<string>(drawn.GetRange(start, size));
                    Assert.That(round.Count, Is.EqualTo(size), "seed " + seed + " repeats an event too early");
                }
            }
        }

        [Test]
        public void AMapWithOneEventUsesItAtEveryEventStop()
        {
            RunContent content = RunTestContent.Create(RunTestPlay.QuietEvent());

            foreach (int seed in new[] { 1, 2, 3, 4, 5 })
            {
                foreach (MapStop stop in StopsOf(ActMapGenerator.Generate(seed, content), StopType.Event))
                {
                    Assert.That(stop.EventId, Is.EqualTo("quiet"));
                }
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameMap()
        {
            foreach (int seed in Seeds())
            {
                Assert.That(JsonUtility.ToJson(MapFor(seed).ToSave()), Is.EqualTo(JsonUtility.ToJson(MapFor(seed).ToSave())), "seed " + seed);
            }
        }

        [Test]
        public void DifferentSeedsGiveDifferentMaps()
        {
            var maps = new HashSet<string>();
            for (int seed = 0; seed < 50; seed++)
            {
                maps.Add(JsonUtility.ToJson(MapFor(seed).ToSave()));
            }

            Assert.That(maps.Count, Is.EqualTo(50));
        }

        [Test]
        public void TheGeneratorsOwnCheckAgreesWithWalkingEveryPath()
        {
            int invalid = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                ActMap candidate = ActMapGenerator.Candidate(new SeededRandom(seed), Content);
                bool probeSaysValid = MapProbe.Problems(candidate).Count == 0;
                invalid += probeSaysValid ? 0 : 1;
                Assert.That(MapChecker.IsValid(candidate), Is.EqualTo(probeSaysValid), "seed " + seed);
            }

            Assert.That(invalid, Is.GreaterThan(0), "no candidate was invalid, so the check was never shown to refuse one");
        }

        [Test]
        public void AMapThatNeededRetriesIsStillTheSameOnEveryCall()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var random = new SeededRandom(RunSeeds.Map(seed));
                ActMap firstDraw = ActMapGenerator.Candidate(random, Content);
                if (MapChecker.IsValid(firstDraw))
                {
                    continue;
                }

                string made = JsonUtility.ToJson(MapFor(seed).ToSave());
                Assert.That(made, Is.Not.EqualTo(JsonUtility.ToJson(firstDraw.ToSave())), "the refused map was used");
                Assert.That(JsonUtility.ToJson(MapFor(seed).ToSave()), Is.EqualTo(made));
                return;
            }

            Assert.Fail("every first draw was valid");
        }

        [Test]
        public void AMapWithAPathThatMeetsNoEliteFailsTheEliteCheck()
        {
            ActMap map = MapFor(1);
            ActMap none = Retyped(map, stop => stop.Type == StopType.Elite ? StopType.Fight : stop.Type);

            Assert.That(MapChecker.ElitesOnPathsInRange(none), Is.False);
            Assert.That(MapProbe.ElitePathProblems(none), Is.Not.Empty);
        }

        [Test]
        public void AMapWhereEveryPathMeetsTwoElitesFailsBecauseNoPathIsSafe()
        {
            ActMap map = MapFor(1);
            ActMap heavy = Retyped(map, stop => stop.Id.Floor == 4 || stop.Id.Floor == 5 ? StopType.Elite : stop.Type);

            Assert.That(MapChecker.ElitesOnPathsInRange(heavy), Is.False);
            Assert.That(MapProbe.ElitePathProblems(heavy), Is.Not.Empty);
        }

        [Test]
        public void AMapWhoseRiskiestPathMeetsOnlyOneEliteFailsTheEliteCheck()
        {
            ActMap map = MapFor(1);
            ActMap oneFloor = Retyped(map, stop => stop.Id.Floor == 7 ? StopType.Elite : stop.Type == StopType.Elite ? StopType.Fight : stop.Type);

            Assert.That(MapProbe.ElitesOnPaths(oneFloor), Is.EqualTo((1, 1)));
            Assert.That(MapChecker.ElitesOnPathsInRange(oneFloor), Is.False);
        }

        [Test]
        public void AMapWhoseRiskiestPathMeetsFiveElitesFailsTheEliteCheck()
        {
            ActMap map = MapFor(1);
            ActMap crowded = Retyped(map, stop => stop.Id.Floor >= 4 && stop.Id.Floor <= 8 && stop.Id.Index == 0 ? StopType.Elite : stop.Type == StopType.Elite ? StopType.Fight : stop.Type);

            Assert.That(MapProbe.ElitesOnPaths(crowded).Most, Is.EqualTo(5));
            Assert.That(MapChecker.ElitesOnPathsInRange(crowded), Is.False);
        }

        [Test]
        public void TheEliteCheckAcceptsThreeAndFourOnTheRiskiestPath()
        {
            foreach (int seed in new[] { 1, 2, 3, 4, 5, 6 })
            {
                ActMap map = MapFor(seed);
                int most = MapProbe.ElitesOnPaths(map).Most;

                Assert.That(MapChecker.ElitesOnPathsInRange(map), Is.True, "seed " + seed);
                Assert.That(most, Is.InRange(3, 4), "seed " + seed);
            }
        }

        [Test]
        public void AMapWithoutMerchantsFailsTheMerchantCheck()
        {
            ActMap map = MapFor(1);
            ActMap none = Retyped(map, stop => stop.Type == StopType.Merchant ? StopType.Camp : stop.Type);

            Assert.That(MapChecker.EveryFloorFourStopReachesMerchant(none), Is.False);
            Assert.That(MapProbe.MerchantProblems(none), Is.Not.Empty);
        }

        [Test]
        public void AMapOfAllFightsFailsTheFightShareCheck()
        {
            ActMap map = MapFor(1);
            ActMap fights = Retyped(map, stop => stop.Id.Floor == RunRules.BOSS_FLOOR ? StopType.Boss : StopType.Fight);

            Assert.That(MapChecker.FightShareInRange(fights), Is.False);
            Assert.That(MapProbe.FightShareProblems(fights), Is.Not.Empty);
        }

        private static IEnumerable<MapStop> StopsOf(ActMap map, StopType type)
        {
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    if (stop.Type == type)
                    {
                        yield return stop;
                    }
                }
            }
        }

        /// <summary>A copy of a map with every stop's type replaced (group and event ids and links kept).</summary>
        private static ActMap Retyped(ActMap map, Func<MapStop, StopType> typeOf)
        {
            var floors = new MapStop[map.FloorCount][];
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                IReadOnlyList<MapStop> stops = map.Floor(floor);
                floors[floor - 1] = new MapStop[stops.Count];
                for (int i = 0; i < stops.Count; i++)
                {
                    floors[floor - 1][i] = new MapStop(stops[i].Id, typeOf(stops[i]), stops[i].GroupId, stops[i].EventId, stops[i].Links);
                }
            }

            return new ActMap(floors);
        }

        private static void AssertAvoidsLinkedGroups(ActMap map, MapStop stop, int seed)
        {
            var linked = new HashSet<string>();
            foreach (MapStop parent in map.Floor(stop.Id.Floor - 1))
            {
                if (parent.GroupId != null && new List<StopId>(parent.Links).Contains(stop.Id))
                {
                    linked.Add(parent.GroupId);
                }
            }

            EnemyGroup chosen = Content.Groups.Find(stop.GroupId);
            IReadOnlyList<EnemyGroup> pool = chosen.Kind == GroupKind.Normal
                ? Content.Groups.NormalGroups(chosen.Stage)
                : chosen.Kind == GroupKind.Elite ? Content.Groups.EliteGroups(chosen.Stage) : Content.Groups.BossGroups();
            int free = 0;
            foreach (EnemyGroup group in pool)
            {
                free += linked.Contains(group.Id) ? 0 : 1;
            }

            if (free > 0)
            {
                Assert.That(linked, Does.Not.Contain(stop.GroupId), "seed " + seed + " " + stop.Id);
            }
        }
    }
}
