using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One road of the map as a polyline in canvas points, from a stop (or the start point) to a stop, walkable by length.</summary>
    public sealed class MapRoad
    {
        private readonly Vector2[] points;
        private readonly float[] distances;

        public MapRoad(StopId? from, StopId to, bool endsAtBoss, Vector2[] points)
        {
            From = from;
            To = to;
            EndsAtBoss = endsAtBoss;
            this.points = points;
            distances = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
            {
                distances[i] = distances[i - 1] + Vector2.Distance(points[i - 1], points[i]);
            }
        }

        /// <summary>The stop the road leaves, or null for the start point.</summary>
        public StopId? From { get; }

        public StopId To { get; }

        public bool EndsAtBoss { get; }

        public IReadOnlyList<Vector2> Points => points;

        public float Length => distances[distances.Length - 1];

        /// <summary>The point that far along the road (clamped to its ends).</summary>
        public Vector2 PointAt(float distance)
        {
            if (distance <= 0f)
            {
                return points[0];
            }

            for (int i = 1; i < points.Length; i++)
            {
                if (distances[i] >= distance)
                {
                    float segment = distances[i] - distances[i - 1];
                    float t = segment > 0f ? (distance - distances[i - 1]) / segment : 0f;
                    return Vector2.Lerp(points[i - 1], points[i], t);
                }
            }

            return points[points.Length - 1];
        }

        /// <summary>Fills <paramref name="into"/> with the part of the road between two distances along it.</summary>
        public void Slice(float start, float end, List<Vector2> into)
        {
            into.Clear();
            into.Add(PointAt(start));
            for (int i = 1; i < points.Length - 1; i++)
            {
                if (distances[i] > start && distances[i] < end)
                {
                    into.Add(points[i]);
                }
            }

            into.Add(PointAt(end));
        }
    }
}
