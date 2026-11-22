using System.Collections.Generic;
using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks where the map's stops are drawn: inside the canvas, in order, with room between them, and no link crossing another.</summary>
    public class MapLayoutTests
    {
        private const float STOP_RADIUS = 28f;
        private const float MIN_GAP = 140f;
        private const int SEEDS = 40;

        private RunContent content;

        [SetUp]
        public void LoadContent()
        {
            content = AssetDatabase.LoadAssetAtPath<RunContentAsset>("Assets/Data/Run/Temp_RunContent.asset").BuildContent();
        }

        [Test]
        public void EveryStopIsInsideTheCanvas()
        {
            foreach (ActMap map in Maps())
            {
                foreach (StopCenter stop in Centers(map))
                {
                    Assert.That(stop.Center.x, Is.InRange(STOP_RADIUS, MapLayout.CANVAS_WIDTH - STOP_RADIUS), stop.Id.ToString());
                    Assert.That(stop.Center.y, Is.InRange(STOP_RADIUS, MapLayout.CANVAS_HEIGHT - STOP_RADIUS), stop.Id.ToString());
                }
            }
        }

        [Test]
        public void StopsOfAFloorKeepTheirOrderWithRoomBetweenThem()
        {
            foreach (ActMap map in Maps())
            {
                for (int floor = 1; floor <= map.FloorCount; floor++)
                {
                    for (int index = 1; index < map.Floor(floor).Count; index++)
                    {
                        float left = MapLayout.CenterOf(new StopId(floor, index - 1), map.Floor(floor).Count).x;
                        float right = MapLayout.CenterOf(new StopId(floor, index), map.Floor(floor).Count).x;
                        Assert.Greater(right - left, MIN_GAP, "floor " + floor);
                    }
                }
            }
        }

        [Test]
        public void EachFloorIsAboveTheOneBelow()
        {
            ActMap map = Maps()[0];
            for (int floor = 2; floor <= map.FloorCount; floor++)
            {
                float lowestOfThisFloor = float.MinValue;
                foreach (MapStop stop in map.Floor(floor))
                {
                    lowestOfThisFloor = Mathf.Max(lowestOfThisFloor, MapLayout.CenterOf(stop.Id, map.Floor(floor).Count).y);
                }

                float highestOfFloorBelow = float.MaxValue;
                foreach (MapStop stop in map.Floor(floor - 1))
                {
                    highestOfFloorBelow = Mathf.Min(highestOfFloorBelow, MapLayout.CenterOf(stop.Id, map.Floor(floor - 1).Count).y);
                }

                Assert.Less(lowestOfThisFloor, highestOfFloorBelow, "floor " + floor);
            }
        }

        [Test]
        public void TheBossIsInTheMiddleAtTheTop()
        {
            ActMap map = Maps()[0];
            Vector2 boss = MapLayout.CenterOf(map.Boss.Id, 1);

            Assert.AreEqual(MapLayout.CANVAS_WIDTH / 2f, boss.x, 0.001f);
            foreach (StopCenter stop in Centers(map))
            {
                Assert.LessOrEqual(boss.y, stop.Center.y);
            }
        }

        [Test]
        public void AStopAlwaysStandsInTheSamePlace()
        {
            var id = new StopId(5, 2);

            Assert.AreEqual(MapLayout.CenterOf(id, 4), MapLayout.CenterOf(id, 4));
            Assert.AreNotEqual(MapLayout.CenterOf(new StopId(5, 2), 4), MapLayout.CenterOf(new StopId(6, 2), 4));
        }

        [Test]
        public void NoLinkCrossesAnotherOnScreen()
        {
            foreach (ActMap map in Maps())
            {
                for (int floor = 1; floor < map.FloorCount; floor++)
                {
                    var segments = new List<(StopId from, StopId to)>();
                    foreach (MapStop stop in map.Floor(floor))
                    {
                        foreach (StopId link in stop.Links)
                        {
                            segments.Add((stop.Id, link));
                        }
                    }

                    for (int a = 0; a < segments.Count; a++)
                    {
                        for (int b = a + 1; b < segments.Count; b++)
                        {
                            if (segments[a].from == segments[b].from || segments[a].to == segments[b].to)
                            {
                                continue;
                            }

                            Assert.IsFalse(Crosses(map, segments[a], segments[b]), "floor " + floor);
                        }
                    }
                }
            }
        }

        private List<ActMap> Maps()
        {
            var maps = new List<ActMap>();
            for (int seed = 1; seed <= SEEDS; seed++)
            {
                maps.Add(RunState.Start(content, seed).Map);
            }

            return maps;
        }

        private static List<StopCenter> Centers(ActMap map)
        {
            var centers = new List<StopCenter>();
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    centers.Add(new StopCenter(stop.Id, MapLayout.CenterOf(stop.Id, map.Floor(floor).Count)));
                }
            }

            return centers;
        }

        private static bool Crosses(ActMap map, (StopId from, StopId to) first, (StopId from, StopId to) second)
        {
            Vector2 a = MapLayout.CenterOf(first.from, map.Floor(first.from.Floor).Count);
            Vector2 b = MapLayout.CenterOf(first.to, map.Floor(first.to.Floor).Count);
            Vector2 c = MapLayout.CenterOf(second.from, map.Floor(second.from.Floor).Count);
            Vector2 d = MapLayout.CenterOf(second.to, map.Floor(second.to.Floor).Count);
            return Side(a, b, c) * Side(a, b, d) < 0f && Side(c, d, a) * Side(c, d, b) < 0f;
        }

        private static float Side(Vector2 from, Vector2 to, Vector2 point)
        {
            return (to.x - from.x) * (point.y - from.y) - (to.y - from.y) * (point.x - from.x);
        }

        private readonly struct StopCenter
        {
            public StopCenter(StopId id, Vector2 center)
            {
                Id = id;
                Center = center;
            }

            public StopId Id { get; }
            public Vector2 Center { get; }
        }
    }
}
