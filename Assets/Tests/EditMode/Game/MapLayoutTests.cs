using System.Collections.Generic;
using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks where the map's stops are drawn, over many seeds: inside the canvas, in order, never overlapping, with clear space
    /// between neighbouring floors, no link crossing another or running through a stop it does not connect.
    /// </summary>
    public class MapLayoutTests
    {
        private const float CLEAR_ROWS = 1.5f * MapLayout.STOP_DIAMETER;
        private const float LINK_MARGIN = 6f;
        private const int SEEDS = 60;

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
                MapLayout layout = LayoutOf(map);
                foreach (StopCenter stop in Centers(map, layout))
                {
                    float radius = layout.DiameterOf(stop.Id) / 2f;
                    Assert.That(stop.Center.x, Is.InRange(radius, layout.Width - radius), stop.Id.ToString());
                    Assert.That(stop.Center.y, Is.InRange(radius, layout.Height - radius), stop.Id.ToString());
                }
            }
        }

        [Test]
        public void NoStopOverlapsAnother()
        {
            foreach (ActMap map in Maps())
            {
                MapLayout layout = LayoutOf(map);
                List<StopCenter> centers = Centers(map, layout);
                for (int a = 0; a < centers.Count; a++)
                {
                    for (int b = a + 1; b < centers.Count; b++)
                    {
                        float needed = (layout.DiameterOf(centers[a].Id) + layout.DiameterOf(centers[b].Id)) / 2f;
                        Assert.Greater(Vector2.Distance(centers[a].Center, centers[b].Center), needed, centers[a].Id + " and " + centers[b].Id);
                    }
                }
            }
        }

        [Test]
        public void StopsOfAFloorKeepTheirOrderWithAStopWidthBetweenThem()
        {
            foreach (ActMap map in Maps())
            {
                MapLayout layout = LayoutOf(map);
                for (int floor = 1; floor <= map.FloorCount; floor++)
                {
                    for (int index = 1; index < map.Floor(floor).Count; index++)
                    {
                        float left = layout.CenterOf(new StopId(floor, index - 1), map.Floor(floor).Count).x;
                        float right = layout.CenterOf(new StopId(floor, index), map.Floor(floor).Count).x;
                        Assert.Greater(right - left, 2f * MapLayout.STOP_DIAMETER, "floor " + floor);
                    }
                }
            }
        }

        [Test]
        public void StopsOfNeighbouringFloorsKeepOneAndAHalfStopWidthsOfClearSpaceBetweenThem()
        {
            foreach (ActMap map in Maps())
            {
                MapLayout layout = LayoutOf(map);
                for (int floor = 2; floor <= map.FloorCount; floor++)
                {
                    foreach (MapStop upper in map.Floor(floor))
                    {
                        foreach (MapStop lower in map.Floor(floor - 1))
                        {
                            float upperY = layout.CenterOf(upper.Id, map.Floor(floor).Count).y;
                            float lowerY = layout.CenterOf(lower.Id, map.Floor(floor - 1).Count).y;
                            float clear = lowerY - upperY - (layout.DiameterOf(upper.Id) + layout.DiameterOf(lower.Id)) / 2f;
                            Assert.GreaterOrEqual(clear, CLEAR_ROWS, upper.Id + " over " + lower.Id);
                        }
                    }
                }
            }
        }

        [Test]
        public void TheBossIsInTheMiddleAtTheTop()
        {
            ActMap map = Maps()[0];
            MapLayout layout = LayoutOf(map);
            Vector2 boss = layout.CenterOf(map.Boss.Id, 1);

            Assert.AreEqual(layout.Width / 2f, boss.x, 0.001f);
            foreach (StopCenter stop in Centers(map, layout))
            {
                Assert.LessOrEqual(boss.y, stop.Center.y);
            }
        }

        [Test]
        public void TheStartPointIsBelowEveryStopOfFloorOne()
        {
            ActMap map = Maps()[0];
            MapLayout layout = LayoutOf(map);

            foreach (MapStop stop in map.Floor(1))
            {
                Assert.Greater(layout.StartPoint.y, layout.CenterOf(stop.Id, map.Floor(1).Count).y + MapLayout.STOP_DIAMETER);
            }
        }

        [Test]
        public void AStopAlwaysStandsInTheSamePlace()
        {
            MapLayout layout = new MapLayout(new MapLayoutSettings(), RunRules.BOSS_FLOOR);
            var id = new StopId(5, 2);

            Assert.AreEqual(layout.CenterOf(id, 4), layout.CenterOf(id, 4));
            Assert.AreNotEqual(layout.CenterOf(new StopId(5, 2), 4), layout.CenterOf(new StopId(6, 2), 4));
        }

        [Test]
        public void NoLinkCrossesAnotherOnScreen()
        {
            foreach (ActMap map in Maps())
            {
                MapLayout layout = LayoutOf(map);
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

                            Assert.IsFalse(Crosses(map, layout, segments[a], segments[b]), "floor " + floor);
                        }
                    }
                }
            }
        }

        [Test]
        public void NoLinkRunsThroughAStopItDoesNotConnect()
        {
            foreach (ActMap map in Maps())
            {
                MapLayout layout = LayoutOf(map);
                List<StopCenter> centers = Centers(map, layout);
                foreach (MapStop stop in map.Floor(1))
                {
                    AssertClear(layout, centers, null, stop.Id, layout.StartPoint, layout.CenterOf(stop.Id, map.Floor(1).Count));
                }

                for (int floor = 1; floor < map.FloorCount; floor++)
                {
                    foreach (MapStop stop in map.Floor(floor))
                    {
                        foreach (StopId link in stop.Links)
                        {
                            AssertClear(layout, centers, stop.Id, link, layout.CenterOf(stop.Id, map.Floor(floor).Count), layout.CenterOf(link, map.Floor(link.Floor).Count));
                        }
                    }
                }
            }
        }

        [Test]
        public void TheScrollOffsetPutsTheFocusThatFarUpTheViewAndStaysInsideTheMap()
        {
            Assert.AreEqual(400f, MapScroller.TargetOffset(1000f, 800f, 2400f, 0.25f), 0.001f, "the focus a quarter of the way up");
            Assert.AreEqual(0f, MapScroller.TargetOffset(100f, 800f, 2400f, 0.25f), 0.001f, "not above the top of the map");
            Assert.AreEqual(1600f, MapScroller.TargetOffset(2300f, 800f, 2400f, 0.25f), 0.001f, "not below the bottom of the map");
            Assert.AreEqual(0f, MapScroller.TargetOffset(500f, 800f, 600f, 0.25f), 0.001f, "a map shorter than the view does not scroll");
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

        private static MapLayout LayoutOf(ActMap map)
        {
            return new MapLayout(new MapLayoutSettings(), map.FloorCount);
        }

        private static List<StopCenter> Centers(ActMap map, MapLayout layout)
        {
            var centers = new List<StopCenter>();
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    centers.Add(new StopCenter(stop.Id, layout.CenterOf(stop.Id, map.Floor(floor).Count)));
                }
            }

            return centers;
        }

        /// <summary>Asserts every stop but the link's own two ends is a stop's radius and a margin away from the link.</summary>
        private static void AssertClear(MapLayout layout, List<StopCenter> centers, StopId? from, StopId to, Vector2 start, Vector2 end)
        {
            foreach (StopCenter stop in centers)
            {
                if (stop.Id == to || (from.HasValue && stop.Id == from.Value))
                {
                    continue;
                }

                float distance = DistanceToSegment(stop.Center, start, end);
                Assert.GreaterOrEqual(distance, layout.DiameterOf(stop.Id) / 2f + LINK_MARGIN, "the link to " + to + " passes " + stop.Id);
            }
        }

        private static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 along = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(point - start, along) / along.sqrMagnitude);
            return Vector2.Distance(point, start + along * t);
        }

        private static bool Crosses(ActMap map, MapLayout layout, (StopId from, StopId to) first, (StopId from, StopId to) second)
        {
            Vector2 a = layout.CenterOf(first.from, map.Floor(first.from.Floor).Count);
            Vector2 b = layout.CenterOf(first.to, map.Floor(first.to.Floor).Count);
            Vector2 c = layout.CenterOf(second.from, map.Floor(second.from.Floor).Count);
            Vector2 d = layout.CenterOf(second.to, map.Floor(second.to.Floor).Count);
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
