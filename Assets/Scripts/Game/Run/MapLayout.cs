using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Where each stop of the map is drawn: the 14 floors from the bottom of the canvas to the top, the stops of a floor
    /// spread across it in order (so the links, which never cross in the rules, never cross on screen), each nudged a
    /// little by a fixed amount so the map does not look like a grid. Positions are in the map canvas's own points
    /// (Run.uss makes it 1000 x 960).
    /// </summary>
    public static class MapLayout
    {
        public const float CANVAS_WIDTH = 1000f;
        public const float CANVAS_HEIGHT = 960f;

        private const float FLOOR_SPACING = 66f;
        private const float BOTTOM_MARGIN = 50f;
        private const float START_MARGIN = 14f;
        private const float WIDE_SPACING = 215f;
        private const float NARROW_SPACING = 270f;
        private const float JITTER_X = 16f;
        private const float JITTER_Y = 8f;

        /// <summary>Where the first links start, below floor 1.</summary>
        public static Vector2 StartPoint => new Vector2(CANVAS_WIDTH / 2f, CANVAS_HEIGHT - START_MARGIN);

        /// <summary>The centre of a stop.</summary>
        /// <param name="stopsOnFloor">How many stops its floor has (3 or 4, or 1 for the boss).</param>
        public static Vector2 CenterOf(StopId id, int stopsOnFloor)
        {
            float y = CANVAS_HEIGHT - BOTTOM_MARGIN - (id.Floor - 1) * FLOOR_SPACING;
            if (stopsOnFloor <= 1)
            {
                return new Vector2(CANVAS_WIDTH / 2f, y);
            }

            float spacing = stopsOnFloor >= RunRules.MAX_STOPS_PER_FLOOR ? WIDE_SPACING : NARROW_SPACING;
            float x = CANVAS_WIDTH / 2f + (id.Index - (stopsOnFloor - 1) / 2f) * spacing;
            return new Vector2(x + Jitter(id, 1) * JITTER_X, y + Jitter(id, 2) * JITTER_Y);
        }

        /// <summary>A fixed pseudo-random value from -1 to 1 for a stop (the same every time).</summary>
        private static float Jitter(StopId id, int salt)
        {
            unchecked
            {
                int hash = id.Floor * 73856093 ^ id.Index * 19349663 ^ salt * 83492791;
                hash ^= hash >> 13;
                hash *= 0x5bd1e995;
                hash ^= hash >> 15;
                return (hash & 0xFFFF) / 32767.5f - 1f;
            }
        }
    }
}
