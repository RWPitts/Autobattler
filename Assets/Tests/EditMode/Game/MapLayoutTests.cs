using System.Collections.Generic;
using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks where the map's stops and roads are drawn with the default numbers, over many seeds: inside the canvas and their
    /// band, floors left to right, never crowding each other or the screen's panels, no road crossing another or running past
    /// a stop it does not join.
    /// </summary>
    public class MapLayoutTests
    {
        private const int SEEDS = 200;
        private const float FLOOR_GAP = 60f;
        private const float STOP_SPACING = 1.15f;
        private const float ROAD_MARGIN = 8f;

        /// <summary>The panels drawn over the map: the top bar's left part, the legend and the boss card.</summary>
        private static readonly Rect[] HUD_RECTS =
        {
            Rect.MinMaxRect(0f, 0f, 720f, 130f),
            Rect.MinMaxRect(25f, 990f, 680f, 1065f),
            Rect.MinMaxRect(1595f, 680f, 1890f, 990f),
        };

        private readonly MapLayoutSettings settings = new MapLayoutSettings();
        private List<LaidOutMap> maps;

        [OneTimeSetUp]
        public void LayOutMaps()
        {
            RunContent content = AssetDatabase.LoadAssetAtPath<RunContentAsset>("Assets/Data/Run/Temp_RunContent.asset").BuildContent();
            maps = new List<LaidOutMap>();
            for (int seed = 1; seed <= SEEDS; seed++)
            {
                maps.Add(new LaidOutMap(RunState.Start(content, seed).Map, settings));
            }
        }

        [Test]
        public void EveryStopIsInsideTheCanvasAndItsBand()
        {
            foreach (LaidOutMap map in maps)
            {
                foreach (StopCenter stop in map.Centers)
                {
                    float radius = map.Layout.DiameterOf(stop.Id) / 2f;
                    Assert.That(stop.Center.x, Is.InRange(radius, MapLayout.CANVAS_WIDTH - radius), stop.Id.ToString());
                    Assert.That(stop.Center.y, Is.InRange(radius, MapLayout.CANVAS_HEIGHT - radius), stop.Id.ToString());
                    if (stop.Id.Floor >= map.Map.FloorCount)
                    {
                        continue;
                    }

                    float bandY = map.Layout.BandY(stop.Id.Index, map.Map.Floor(stop.Id.Floor).Count);
                    Assert.That(stop.Center.y, Is.InRange(settings.BandTop - settings.NudgeY, settings.BandBottom + settings.NudgeY), stop.Id.ToString());
                    Assert.That(stop.Center.y, Is.InRange(bandY - settings.NudgeY, bandY + settings.NudgeY), stop.Id.ToString());
                    float floorX = map.Layout.FloorX(stop.Id.Floor);
                    Assert.That(stop.Center.x, Is.InRange(floorX - settings.NudgeX, floorX + settings.NudgeX), stop.Id.ToString());
                }
            }
        }

        [Test]
        public void EveryStopOfAFloorIsWellRightOfEveryStopOfTheFloorBefore()
        {
            foreach (LaidOutMap map in maps)
            {
                for (int floor = 2; floor <= map.Map.FloorCount; floor++)
                {
                    foreach (MapStop right in map.Map.Floor(floor))
                    {
                        foreach (MapStop left in map.Map.Floor(floor - 1))
                        {
                            Assert.GreaterOrEqual(map.CenterOf(right.Id).x - map.CenterOf(left.Id).x, FLOOR_GAP, left.Id + " and " + right.Id);
                        }
                    }
                }
            }
        }

        [Test]
        public void TheBossIsAtItsPoint()
        {
            LaidOutMap map = maps[0];

            Assert.AreEqual(settings.BossCenter, map.CenterOf(map.Map.Boss.Id));
        }

        [Test]
        public void TheStartIsLeftOfEveryStopOfFloorOne()
        {
            foreach (LaidOutMap map in maps)
            {
                foreach (MapStop stop in map.Map.Floor(1))
                {
                    Assert.Less(map.Layout.StartPoint.x, map.CenterOf(stop.Id).x - MapLayout.STOP_DIAMETER / 2f, stop.Id.ToString());
                }
            }
        }

        [Test]
        public void AFloorsStopsKeepTheirOrderFromTopToBottom()
        {
            foreach (LaidOutMap map in maps)
            {
                for (int floor = 1; floor < map.Map.FloorCount; floor++)
                {
                    for (int index = 1; index < map.Map.Floor(floor).Count; index++)
                    {
                        float above = map.CenterOf(new StopId(floor, index - 1)).y;
                        float below = map.CenterOf(new StopId(floor, index)).y;
                        Assert.Greater(below, above, "floor " + floor);
                    }
                }
            }
        }

        [Test]
        public void NoTwoStopsAreCloserThanOneAndALittleStopWidths()
        {
            foreach (LaidOutMap map in maps)
            {
                List<StopCenter> centers = map.Centers;
                for (int a = 0; a < centers.Count; a++)
                {
                    for (int b = a + 1; b < centers.Count; b++)
                    {
                        float needed = STOP_SPACING * (map.Layout.DiameterOf(centers[a].Id) + map.Layout.DiameterOf(centers[b].Id)) / 2f;
                        Assert.GreaterOrEqual(Vector2.Distance(centers[a].Center, centers[b].Center), needed, centers[a].Id + " and " + centers[b].Id);
                    }
                }
            }
        }

        [Test]
        public void NoTwoRoadsCross()
        {
            foreach (LaidOutMap map in maps)
            {
                IReadOnlyList<MapRoad> roads = map.Roads.All;
                for (int a = 0; a < roads.Count; a++)
                {
                    for (int b = a + 1; b < roads.Count; b++)
                    {
                        if (ShareAnEnd(roads[a], roads[b]) || !BoundsOf(roads[a]).Overlaps(BoundsOf(roads[b])))
                        {
                            continue;
                        }

                        Assert.IsFalse(Cross(roads[a], roads[b]), NameOf(roads[a]) + " crosses " + NameOf(roads[b]));
                    }
                }
            }
        }

        [Test]
        public void NoRoadRunsCloseToAStopItDoesNotJoin()
        {
            foreach (LaidOutMap map in maps)
            {
                foreach (MapRoad road in map.Roads.All)
                {
                    Rect bounds = BoundsOf(road);
                    foreach (StopCenter stop in map.Centers)
                    {
                        if (stop.Id == road.To || (road.From.HasValue && stop.Id == road.From.Value))
                        {
                            continue;
                        }

                        float needed = map.Layout.DiameterOf(stop.Id) / 2f + ROAD_MARGIN;
                        if (stop.Center.x < bounds.xMin - needed || stop.Center.x > bounds.xMax + needed)
                        {
                            continue;
                        }

                        Assert.GreaterOrEqual(DistanceToRoad(stop.Center, road), needed, NameOf(road) + " passes " + stop.Id);
                    }
                }
            }
        }

        [Test]
        public void AStopAlwaysStandsInTheSamePlace()
        {
            var layout = new MapLayout(new MapLayoutSettings(), RunRules.BOSS_FLOOR);
            var id = new StopId(5, 2);

            Assert.AreEqual(layout.CenterOf(id, 4), layout.CenterOf(id, 4));
            Assert.AreNotEqual(layout.CenterOf(new StopId(5, 2), 4), layout.CenterOf(new StopId(6, 2), 4));
        }

        [Test]
        public void EveryStopStaysClearOfTheScreensPanels()
        {
            foreach (LaidOutMap map in maps)
            {
                foreach (StopCenter stop in map.Centers)
                {
                    float radius = map.Layout.DiameterOf(stop.Id) / 2f;
                    foreach (Rect panel in HUD_RECTS)
                    {
                        Vector2 nearest = new Vector2(Mathf.Clamp(stop.Center.x, panel.xMin, panel.xMax), Mathf.Clamp(stop.Center.y, panel.yMin, panel.yMax));
                        Assert.GreaterOrEqual(Vector2.Distance(nearest, stop.Center), radius, stop.Id + " under the panel at " + panel);
                    }
                }
            }
        }

        private static bool ShareAnEnd(MapRoad first, MapRoad second)
        {
            return first.From == second.From || first.To == second.To || first.From == second.To || second.From == first.To;
        }

        private static string NameOf(MapRoad road)
        {
            return (road.From.HasValue ? road.From.Value.ToString() : "start") + "->" + road.To;
        }

        private static Rect BoundsOf(MapRoad road)
        {
            Vector2 min = road.Points[0];
            Vector2 max = road.Points[0];
            foreach (Vector2 point in road.Points)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static bool Cross(MapRoad first, MapRoad second)
        {
            for (int i = 1; i < first.Points.Count; i++)
            {
                for (int j = 1; j < second.Points.Count; j++)
                {
                    if (SegmentsCross(first.Points[i - 1], first.Points[i], second.Points[j - 1], second.Points[j]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            return Side(a, b, c) * Side(a, b, d) < 0f && Side(c, d, a) * Side(c, d, b) < 0f;
        }

        private static float Side(Vector2 from, Vector2 to, Vector2 point)
        {
            return (to.x - from.x) * (point.y - from.y) - (to.y - from.y) * (point.x - from.x);
        }

        private static float DistanceToRoad(Vector2 point, MapRoad road)
        {
            float nearest = float.MaxValue;
            for (int i = 1; i < road.Points.Count; i++)
            {
                Vector2 start = road.Points[i - 1];
                Vector2 along = road.Points[i] - start;
                float t = Mathf.Clamp01(Vector2.Dot(point - start, along) / along.sqrMagnitude);
                nearest = Mathf.Min(nearest, Vector2.Distance(point, start + along * t));
            }

            return nearest;
        }

        /// <summary>A map with its layout, its roads and every stop's centre.</summary>
        private sealed class LaidOutMap
        {
            public LaidOutMap(ActMap map, MapLayoutSettings settings)
            {
                Map = map;
                Layout = new MapLayout(settings, map.FloorCount);
                Roads = new MapRoads(map, Layout);
                for (int floor = 1; floor <= map.FloorCount; floor++)
                {
                    foreach (MapStop stop in map.Floor(floor))
                    {
                        Centers.Add(new StopCenter(stop.Id, CenterOf(stop.Id)));
                    }
                }
            }

            public ActMap Map { get; }
            public MapLayout Layout { get; }
            public MapRoads Roads { get; }
            public List<StopCenter> Centers { get; } = new List<StopCenter>();

            public Vector2 CenterOf(StopId id)
            {
                return Layout.CenterOf(id, Map.Floor(id.Floor).Count);
            }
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
