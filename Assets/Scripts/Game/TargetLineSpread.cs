using System.Collections.Generic;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Keeps first-target lines from lying on top of each other. Every line is shifted sideways, to the left of the way
    /// it points, so two lines between the same two cells (one each way) or in one column run side by side. A line
    /// that would still lie exactly on top of an earlier one of the same direction is moved a further step. Positions
    /// are panel points (the y axis points down). Plain maths, no UI.
    /// </summary>
    public static class TargetLineSpread
    {
        private const float SAME_DIRECTION = 0.9999f;
        private const float SAME_LINE_PIXELS = 1f;
        private const float MIN_LENGTH = 0.001f;

        /// <summary>The unit vector to the left of a direction of travel, as seen on screen (y down): up the screen it is the screen's left.</summary>
        public static Vector2 LeftOf(Vector2 direction)
        {
            return new Vector2(direction.y, -direction.x);
        }

        /// <summary>
        /// How far, in pixels, each line is shifted to the left of its direction: <paramref name="sideOffset"/>, plus
        /// <paramref name="stackSpread"/> for each step of a pile of lines on one stretch. A line takes the lowest step
        /// no earlier line it overlaps has taken.
        /// </summary>
        public static float[] Offsets(IReadOnlyList<(Vector2 start, Vector2 end)> lines, float sideOffset, float stackSpread)
        {
            var offsets = new float[lines.Count];
            var steps = new int[lines.Count];
            for (int i = 0; i < lines.Count; i++)
            {
                var taken = new HashSet<int>();
                for (int j = 0; j < i; j++)
                {
                    if (LieOnEachOther(lines[j], lines[i]))
                    {
                        taken.Add(steps[j]);
                    }
                }

                int step = 0;
                while (taken.Contains(step))
                {
                    step++;
                }

                steps[i] = step;
                offsets[i] = sideOffset + step * stackSpread;
            }

            return offsets;
        }

        /// <summary>Whether two lines point the same way, lie on one straight line and share a stretch of it.</summary>
        public static bool LieOnEachOther((Vector2 start, Vector2 end) a, (Vector2 start, Vector2 end) b)
        {
            Vector2 a1 = a.end - a.start;
            Vector2 b1 = b.end - b.start;
            float lengthA = a1.magnitude;
            float lengthB = b1.magnitude;
            if (lengthA < MIN_LENGTH || lengthB < MIN_LENGTH)
            {
                return false;
            }

            Vector2 direction = a1 / lengthA;
            if (Vector2.Dot(direction, b1 / lengthB) < SAME_DIRECTION)
            {
                return false;
            }

            Vector2 toB = b.start - a.start;
            float sideways = direction.x * toB.y - direction.y * toB.x;
            if (Mathf.Abs(sideways) > SAME_LINE_PIXELS)
            {
                return false;
            }

            float bFrom = Vector2.Dot(toB, direction);
            float bTo = bFrom + lengthB;
            return bFrom < lengthA - SAME_LINE_PIXELS && bTo > SAME_LINE_PIXELS;
        }
    }
}
