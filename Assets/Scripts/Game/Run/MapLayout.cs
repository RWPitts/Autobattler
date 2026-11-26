using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Where each stop of the map is drawn on its fixed canvas: the start point on the left, the floors as columns from left to
    /// right, a floor's stops spread top to bottom in order (so the roads, which never cross in the rules, never cross on
    /// screen), each nudged a little by a fixed amount so the map does not look like a grid, and the boss alone on the right.
    /// Positions are in the canvas's own points; the numbers come from <see cref="MapLayoutSettings"/>.
    /// </summary>
    public sealed class MapLayout
    {
        /// <summary>Points across of the map canvas.</summary>
        public const float CANVAS_WIDTH = 1920f;

        /// <summary>Points down of the map canvas.</summary>
        public const float CANVAS_HEIGHT = 1080f;

        /// <summary>Points across of a stop's circle (the size of <c>.stop</c> in Run.uss).</summary>
        public const float STOP_DIAMETER = 72f;

        /// <summary>Points across of the boss's circle (the size of <c>.stop--boss</c> in Run.uss).</summary>
        public const float BOSS_DIAMETER = 140f;

        private readonly MapLayoutSettings settings;
        private readonly int floorCount;

        /// <param name="floorCount">How many floors the map has, the boss's included: the last one is the boss alone.</param>
        public MapLayout(MapLayoutSettings settings, int floorCount)
        {
            this.settings = settings;
            this.floorCount = floorCount;
        }

        public float Width => CANVAS_WIDTH;

        public float Height => CANVAS_HEIGHT;

        /// <summary>Where the first roads start, left of floor 1.</summary>
        public Vector2 StartPoint => settings.StartPoint;

        /// <summary>How much the roads curve (see <see cref="MapLayoutSettings.RoadBend"/>).</summary>
        public float RoadBend => settings.RoadBend;

        /// <summary>The x of a floor's column before any nudge. The boss's floor is at the boss's centre.</summary>
        public float FloorX(int floor)
        {
            if (floor >= floorCount)
            {
                return settings.BossCenter.x;
            }

            int lastFloor = floorCount - 1;
            float spacing = lastFloor > 1 ? (settings.LastFloorX - settings.FirstFloorX) / (lastFloor - 1) : 0f;
            return settings.FirstFloorX + (floor - 1) * spacing;
        }

        /// <summary>The y of a stop before any nudge: its floor's stops spread evenly over the band, in index order from the top.</summary>
        public float BandY(int index, int stopsOnFloor)
        {
            return settings.BandTop + (settings.BandBottom - settings.BandTop) * (index + 0.5f) / stopsOnFloor;
        }

        /// <summary>The centre of a stop.</summary>
        /// <param name="stopsOnFloor">How many stops its floor has (3 or 4, or 1 for the boss).</param>
        public Vector2 CenterOf(StopId id, int stopsOnFloor)
        {
            if (id.Floor >= floorCount)
            {
                return settings.BossCenter;
            }

            float x = FloorX(id.Floor) + Jitter(id, 1) * settings.NudgeX;
            float y = BandY(id.Index, stopsOnFloor) + Jitter(id, 2) * settings.NudgeY;
            return new Vector2(x, y);
        }

        public float DiameterOf(StopId id)
        {
            return id.Floor >= floorCount ? BOSS_DIAMETER : STOP_DIAMETER;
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
