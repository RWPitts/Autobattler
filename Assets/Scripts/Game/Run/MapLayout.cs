using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Where each stop of the map is drawn: the floors one above the other from the bottom of the canvas up to the boss, the
    /// stops of a floor spread evenly across its width in order (so the links, which never cross in the rules, never cross on
    /// screen), each nudged a little by a fixed amount so the map does not look like a grid. Positions are in the map canvas's
    /// own points; the spacing comes from <see cref="MapLayoutSettings"/>.
    /// </summary>
    public sealed class MapLayout
    {
        /// <summary>Points across of a stop's circle (the size of <c>.stop</c> in Run.uss).</summary>
        public const float STOP_DIAMETER = 56f;

        /// <summary>Points across of the boss's circle (the size of <c>.stop--boss</c> in Run.uss).</summary>
        public const float BOSS_DIAMETER = 92f;

        private readonly MapLayoutSettings settings;
        private readonly int floorCount;

        /// <param name="floorCount">How many floors the map has, the boss's included: the last one is drawn alone, in the middle.</param>
        public MapLayout(MapLayoutSettings settings, int floorCount)
        {
            this.settings = settings;
            this.floorCount = floorCount;
        }

        public float Width => settings.Width;

        /// <summary>Height of the canvas: every floor and the start point under the first.</summary>
        public float Height => settings.TopMargin + (floorCount - 1) * settings.FloorSpacing + settings.StartDistance + settings.BottomMargin;

        /// <summary>Where the first links start, below floor 1.</summary>
        public Vector2 StartPoint => new Vector2(Width / 2f, FloorY(0));

        /// <summary>The height of a floor's row, before any nudge. Floor 0 is the start point.</summary>
        public float FloorY(int floor)
        {
            return floor <= 0
                ? FloorY(1) + settings.StartDistance
                : settings.TopMargin + (floorCount - floor) * settings.FloorSpacing;
        }

        /// <summary>The centre of a stop.</summary>
        /// <param name="stopsOnFloor">How many stops its floor has (3 or 4, or 1 for the boss).</param>
        public Vector2 CenterOf(StopId id, int stopsOnFloor)
        {
            float y = FloorY(id.Floor);
            if (stopsOnFloor <= 1)
            {
                return new Vector2(Width / 2f, y);
            }

            float usable = Width - 2f * settings.SideMargin;
            float x = settings.SideMargin + usable * (id.Index + 0.5f) / stopsOnFloor;
            return new Vector2(x + Jitter(id, 1) * settings.JitterX, y + Jitter(id, 2) * settings.JitterY);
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
