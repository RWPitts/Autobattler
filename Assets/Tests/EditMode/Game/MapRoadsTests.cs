using System.Collections.Generic;
using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks the map's curved roads: where they start and end, that every link has one, and walking one by length.</summary>
    public class MapRoadsTests
    {
        private ActMap map;
        private MapLayout layout;
        private MapRoads roads;

        [SetUp]
        public void BuildRoads()
        {
            RunContent content = AssetDatabase.LoadAssetAtPath<RunContentAsset>("Assets/Data/Run/Temp_RunContent.asset").BuildContent();
            map = RunState.Start(content, 7).Map;
            layout = new MapLayout(new MapLayoutSettings(), map.FloorCount);
            roads = new MapRoads(map, layout);
        }

        [Test]
        public void ARoadStartsAndEndsAtItsStopsCentres()
        {
            foreach (MapRoad road in roads.All)
            {
                Vector2 from = road.From.HasValue ? CenterOf(road.From.Value) : layout.StartPoint;
                Assert.That(Vector2.Distance(road.Points[0], from), Is.LessThan(0.01f));
                Assert.That(Vector2.Distance(road.Points[road.Points.Count - 1], CenterOf(road.To)), Is.LessThan(0.01f));
                Assert.AreEqual(MapRoads.SEGMENTS + 1, road.Points.Count);
            }
        }

        [Test]
        public void TheLookupFindsTheStartRoadsAndEveryLink()
        {
            int expected = map.Floor(1).Count;
            foreach (MapStop stop in map.Floor(1))
            {
                Assert.IsNotNull(roads.Find(null, stop.Id), stop.Id.ToString());
            }

            for (int floor = 1; floor < map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    foreach (StopId link in stop.Links)
                    {
                        MapRoad road = roads.Find(stop.Id, link);
                        Assert.IsNotNull(road, stop.Id + " to " + link);
                        Assert.AreEqual(link, road.To);
                        expected++;
                    }
                }
            }

            Assert.AreEqual(expected, roads.All.Count);
            Assert.IsNull(roads.Find(new StopId(1, 0), new StopId(3, 0)), "no road skips a floor");
        }

        [Test]
        public void ARoadIntoTheBossKnowsIt()
        {
            foreach (MapRoad road in roads.All)
            {
                Assert.AreEqual(road.To == map.Boss.Id, road.EndsAtBoss, road.To.ToString());
            }
        }

        [Test]
        public void ARoadIsWalkedByLength()
        {
            var road = new MapRoad(null, new StopId(1, 0), false, new[] { Vector2.zero, new Vector2(10f, 0f), new Vector2(10f, 10f) });
            var piece = new List<Vector2>();

            road.Slice(5f, 15f, piece);

            Assert.AreEqual(20f, road.Length, 0.001f);
            Assert.AreEqual(new Vector2(10f, 5f), road.PointAt(15f));
            Assert.AreEqual(new Vector2(10f, 10f), road.PointAt(99f), "clamped to the end");
            CollectionAssert.AreEqual(new[] { new Vector2(5f, 0f), new Vector2(10f, 0f), new Vector2(10f, 5f) }, piece);
        }

        private Vector2 CenterOf(StopId id)
        {
            return layout.CenterOf(id, map.Floor(id.Floor).Count);
        }
    }
}
