using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Where the map's stops stand on its fixed 1920x1080 canvas: the start point on the left, floors 1 to 13 as columns
    /// running right, the boss on the right, how much each stop is nudged off the grid, and how much the roads bend. All
    /// lengths are in the canvas's own points.
    /// </summary>
    [Serializable]
    public sealed class MapLayoutSettings
    {
        [SerializeField, Tooltip("Where the first roads start, left of floor 1.")]
        private Vector2 startPoint = new Vector2(58f, 572f);

        [SerializeField, Tooltip("The x of floor 1's column. Keep it far enough right of the start point that the roads to the top and bottom stops of floor 1 stay clear of its middle stops.")]
        private float firstFloorX = 145f;

        [SerializeField, Tooltip("The x of the last floor before the boss. The floors between are spaced evenly; keep the spacing above 1.15 stop widths plus twice the x nudge.")]
        private float lastFloorX = 1530f;

        [SerializeField, Tooltip("The y of the top edge of the band a floor's stops are spread over, in their order from top to bottom.")]
        private float bandTop = 250f;

        [SerializeField, Tooltip("The y of the bottom edge of that band.")]
        private float bandBottom = 900f;

        [SerializeField, Min(0f), Tooltip("The most a stop is nudged left or right (each stop has its own fixed nudge), so the map does not look like a grid.")]
        private float nudgeX = 16f;

        [SerializeField, Min(0f), Tooltip("The most a stop is nudged up or down.")]
        private float nudgeY = 20f;

        [SerializeField, Tooltip("The centre of the boss's lair.")]
        private Vector2 bossCenter = new Vector2(1732f, 600f);

        [SerializeField, Range(0f, 1f), Tooltip("How much the roads curve: how far each end's handle reaches, as a fraction of the road's straight length. 0 draws straight roads.")]
        private float roadBend = 0.25f;

        public Vector2 StartPoint => startPoint;
        public float FirstFloorX => firstFloorX;
        public float LastFloorX => lastFloorX;
        public float BandTop => bandTop;
        public float BandBottom => bandBottom;
        public float NudgeX => nudgeX;
        public float NudgeY => nudgeY;
        public Vector2 BossCenter => bossCenter;
        public float RoadBend => roadBend;
    }
}
