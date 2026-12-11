using System.Collections.Generic;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The flight of one thrown Recruit die across the tray's felt: straight runs from its start (high up, at the
    /// top-right edge) to a wall, from wall to wall, and from the last wall to its rest spot. It slows all the way (an
    /// ease-out over the whole path), touches the felt at each wall it hits and hops lower after each, and spins fast at
    /// first, slowing to upright. The die's whole box stays on the felt. The same seed gives the same flight.
    /// </summary>
    public sealed class DiceThrowPath
    {
        private const float FIRST_HOP = 0.4f;
        private const float HOP_DECAY = 0.55f;
        private const float WALL_MARGIN = 0.15f;
        private const float MIN_SPIN = 0.8f;
        private const float MAX_SPIN = 1.2f;
        private const int WALL_TRIES = 8;

        private readonly List<Vector2> points = new List<Vector2>();
        private readonly List<float> lengths = new List<float>();
        private readonly List<float> times = new List<float>();
        private readonly List<Bounce> bounces = new List<Bounce>();
        private readonly float totalLength;
        private readonly float spin;

        /// <param name="felt">The felt, in the same pixels as the points.</param>
        /// <param name="dieSize">The die's width; its box stays inside the felt.</param>
        /// <param name="start">Where the die enters, moved onto the felt if its box would stick out.</param>
        /// <param name="rest">Where the die comes to rest; the flight ends exactly here.</param>
        /// <param name="bounceCount">How many walls the die hits on its way.</param>
        /// <param name="spinDegrees">About how far the die turns in flight (more or less a fifth, either way).</param>
        /// <param name="random">Picks the walls, where they are hit and the spin.</param>
        public DiceThrowPath(Rect felt, float dieSize, Vector2 start, Vector2 rest, int bounceCount, float spinDegrees, System.Random random)
        {
            float half = dieSize * 0.5f;
            Rect inner = Rect.MinMaxRect(felt.xMin + half, felt.yMin + half, felt.xMax - half, felt.yMax - half);
            points.Add(new Vector2(Mathf.Clamp(start.x, inner.xMin, inner.xMax), Mathf.Clamp(start.y, inner.yMin, inner.yMax)));

            var walls = new List<Wall>();
            for (int i = 0; i < bounceCount; i++)
            {
                Vector2 from = points[points.Count - 1];
                Wall wall = PickWall(from, inner, walls.Count > 0 ? walls[walls.Count - 1] : (Wall?)null, dieSize, random, out Vector2 contact);
                walls.Add(wall);
                points.Add(contact);
            }

            points.Add(rest);
            for (int i = 1; i < points.Count; i++)
            {
                lengths.Add(Vector2.Distance(points[i - 1], points[i]));
                totalLength += lengths[i - 1];
            }

            float covered = 0f;
            times.Add(0f);
            for (int i = 0; i < lengths.Count; i++)
            {
                covered += lengths[i];
                times.Add(i == lengths.Count - 1 ? 1f : TimeAtShare(totalLength > 0f ? covered / totalLength : 1f));
            }

            for (int i = 0; i < walls.Count; i++)
            {
                bounces.Add(new Bounce(times[i + 1], EdgePoint(points[i + 1], walls[i], felt)));
            }

            float turn = MIN_SPIN + (float)random.NextDouble() * (MAX_SPIN - MIN_SPIN);
            spin = spinDegrees * turn * (random.Next(2) == 0 ? -1f : 1f);
        }

        private enum Wall
        {
            Left,
            Right,
            Top,
            Bottom,
        }

        /// <summary>Each wall the die hits, in order.</summary>
        public IReadOnlyList<Bounce> Bounces => bounces;

        /// <summary>Where the die is at <paramref name="progress"/> (0 to 1) of its flight.</summary>
        public Pose Sample(float progress)
        {
            float t = Mathf.Clamp01(progress);
            if (t >= 1f)
            {
                return new Pose(points[points.Count - 1], 0f, 0f);
            }

            float rest = 1f - t;
            float rotation = spin * rest * rest * rest;
            int segment = SegmentAt(t);
            float distance = (1f - rest * rest) * totalLength;
            float before = 0f;
            for (int i = 0; i < segment; i++)
            {
                before += lengths[i];
            }

            float along = lengths[segment] > 0f ? Mathf.Clamp01((distance - before) / lengths[segment]) : 1f;
            Vector2 position = Vector2.Lerp(points[segment], points[segment + 1], along);
            float span = times[segment + 1] - times[segment];
            float within = span > 0f ? Mathf.Clamp01((t - times[segment]) / span) : 1f;
            return new Pose(position, rotation, HeightIn(segment, within));
        }

        /// <summary>The share of the flight's time at which a share of its length is covered (the inverse of the ease-out).</summary>
        private static float TimeAtShare(float share)
        {
            return 1f - Mathf.Sqrt(Mathf.Clamp01(1f - share));
        }

        /// <summary>The die falls from full height to the felt on the first run, then hops lower on each one after.</summary>
        private static float HeightIn(int segment, float within)
        {
            if (segment == 0)
            {
                return 1f - within * within;
            }

            float hop = FIRST_HOP * Mathf.Pow(HOP_DECAY, segment - 1);
            return hop * 4f * within * (1f - within);
        }

        private int SegmentAt(float t)
        {
            for (int i = 0; i < lengths.Count - 1; i++)
            {
                if (t < times[i + 1])
                {
                    return i;
                }
            }

            return lengths.Count - 1;
        }

        /// <summary>A wall the die is not already on (nor the one it just hit), and where along it the die's centre arrives, at least a die away when it can be.</summary>
        private static Wall PickWall(Vector2 from, Rect inner, Wall? last, float dieSize, System.Random random, out Vector2 contact)
        {
            var open = new List<Wall>();
            foreach (Wall wall in new[] { Wall.Left, Wall.Right, Wall.Top, Wall.Bottom })
            {
                if (wall != last && !IsOn(from, wall, inner))
                {
                    open.Add(wall);
                }
            }

            if (open.Count == 0)
            {
                open.Add(last == Wall.Left ? Wall.Right : Wall.Left);
            }

            Wall picked = open[0];
            contact = from;
            for (int i = 0; i < WALL_TRIES; i++)
            {
                picked = open[random.Next(open.Count)];
                float share = WALL_MARGIN + (float)random.NextDouble() * (1f - 2f * WALL_MARGIN);
                contact = PointOn(picked, share, inner);
                if (Vector2.Distance(from, contact) >= dieSize)
                {
                    break;
                }
            }

            return picked;
        }

        private static bool IsOn(Vector2 point, Wall wall, Rect inner)
        {
            const float TOUCH = 1f;
            switch (wall)
            {
                case Wall.Left:
                    return point.x <= inner.xMin + TOUCH;
                case Wall.Right:
                    return point.x >= inner.xMax - TOUCH;
                case Wall.Top:
                    return point.y <= inner.yMin + TOUCH;
                default:
                    return point.y >= inner.yMax - TOUCH;
            }
        }

        /// <summary>The die's centre when it touches a wall, a share of the way along it.</summary>
        private static Vector2 PointOn(Wall wall, float share, Rect inner)
        {
            switch (wall)
            {
                case Wall.Left:
                    return new Vector2(inner.xMin, Mathf.Lerp(inner.yMin, inner.yMax, share));
                case Wall.Right:
                    return new Vector2(inner.xMax, Mathf.Lerp(inner.yMin, inner.yMax, share));
                case Wall.Top:
                    return new Vector2(Mathf.Lerp(inner.xMin, inner.xMax, share), inner.yMin);
                default:
                    return new Vector2(Mathf.Lerp(inner.xMin, inner.xMax, share), inner.yMax);
            }
        }

        /// <summary>Where on the felt's edge a die centred at <paramref name="centre"/> touches a wall.</summary>
        private static Vector2 EdgePoint(Vector2 centre, Wall wall, Rect felt)
        {
            switch (wall)
            {
                case Wall.Left:
                    return new Vector2(felt.xMin, centre.y);
                case Wall.Right:
                    return new Vector2(felt.xMax, centre.y);
                case Wall.Top:
                    return new Vector2(centre.x, felt.yMin);
                default:
                    return new Vector2(centre.x, felt.yMax);
            }
        }

        /// <summary>The die at one moment: its centre, how far it is turned (degrees) and how high it is (1 at the start, 0 on the felt).</summary>
        public readonly struct Pose
        {
            public Pose(Vector2 position, float rotation, float height)
            {
                Position = position;
                Rotation = rotation;
                Height = height;
            }

            public Vector2 Position { get; }
            public float Rotation { get; }
            public float Height { get; }
        }

        /// <summary>The die hitting a wall: when (0 to 1 of the flight) and where on the felt's edge.</summary>
        public readonly struct Bounce
        {
            public Bounce(float time, Vector2 point)
            {
                Time = time;
                Point = point;
            }

            public float Time { get; }
            public Vector2 Point { get; }
        }
    }
}
