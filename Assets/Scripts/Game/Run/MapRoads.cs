using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Every road of a map as a curve: the start point to each stop of floor 1, and each link between stops. A road is a cubic
    /// Bezier whose ends leave along their stop's direction (the average of the directions of all the stop's roads, in and
    /// out), so the roads flow through the stops, sampled into a polyline.
    /// </summary>
    public sealed class MapRoads
    {
        /// <summary>How many straight pieces each curve is drawn with.</summary>
        public const int SEGMENTS = 36;

        private readonly List<MapRoad> roads = new List<MapRoad>();
        private readonly Dictionary<(StopId? from, StopId to), MapRoad> byEnds = new Dictionary<(StopId? from, StopId to), MapRoad>();
        private readonly Dictionary<StopId, Vector2> directions = new Dictionary<StopId, Vector2>();
        private Vector2 startDirection;

        public MapRoads(ActMap map, MapLayout layout)
        {
            var ends = new List<(StopId? from, StopId to)>();
            foreach (MapStop stop in map.Floor(1))
            {
                ends.Add((null, stop.Id));
            }

            for (int floor = 1; floor < map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    foreach (StopId link in stop.Links)
                    {
                        ends.Add((stop.Id, link));
                    }
                }
            }

            Vector2 PositionOf(StopId? id) => id.HasValue ? layout.CenterOf(id.Value, map.Floor(id.Value.Floor).Count) : layout.StartPoint;

            foreach ((StopId? from, StopId to) in ends)
            {
                Vector2 along = (PositionOf(to) - PositionOf(from)).normalized;
                AddDirection(from, along);
                AddDirection(to, along);
            }

            foreach ((StopId? from, StopId to) in ends)
            {
                Vector2 a = PositionOf(from);
                Vector2 b = PositionOf(to);
                float reach = layout.RoadBend * Vector2.Distance(a, b);
                Vector2 handleA = a + DirectionOf(from) * reach;
                Vector2 handleB = b - DirectionOf(to) * reach;
                var road = new MapRoad(from, to, to == map.Boss.Id, Sample(a, handleA, handleB, b));
                roads.Add(road);
                byEnds[(from, to)] = road;
            }
        }

        public IReadOnlyList<MapRoad> All => roads;

        /// <summary>The road from a stop (or null for the start point) to a stop, or null if there is none.</summary>
        public MapRoad Find(StopId? from, StopId to)
        {
            return byEnds.TryGetValue((from, to), out MapRoad road) ? road : null;
        }

        private void AddDirection(StopId? stop, Vector2 along)
        {
            if (!stop.HasValue)
            {
                startDirection += along;
                return;
            }

            directions.TryGetValue(stop.Value, out Vector2 sum);
            directions[stop.Value] = sum + along;
        }

        /// <summary>The way a road leaves or enters a stop: the sum of all its roads' directions, normalised.</summary>
        private Vector2 DirectionOf(StopId? stop)
        {
            Vector2 sum = stop.HasValue ? directions[stop.Value] : startDirection;
            return sum.sqrMagnitude > 1e-6f ? sum.normalized : Vector2.right;
        }

        private static Vector2[] Sample(Vector2 a, Vector2 handleA, Vector2 handleB, Vector2 b)
        {
            var points = new Vector2[SEGMENTS + 1];
            for (int i = 0; i <= SEGMENTS; i++)
            {
                float t = (float)i / SEGMENTS;
                float u = 1f - t;
                points[i] = u * u * u * a + 3f * u * u * t * handleA + 3f * u * t * t * handleB + t * t * t * b;
            }

            return points;
        }
    }
}
