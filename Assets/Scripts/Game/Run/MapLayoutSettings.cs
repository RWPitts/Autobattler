using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>The spacing of the map: how wide it is, how far apart the floors are, and how much each stop is nudged off the grid. All lengths are in the map canvas's own points.</summary>
    [Serializable]
    public sealed class MapLayoutSettings
    {
        [SerializeField, Min(300f), Tooltip("Width of the map. The stops of a floor are spread evenly across it, inside the side margin.")]
        private float width = 1000f;

        [SerializeField, Min(0f), Tooltip("Points between the map's left and right edges and the centres of the outermost stops.")]
        private float sideMargin = 80f;

        [SerializeField, Min(100f), Tooltip("Points from the centre of one floor to the centre of the next. Stops are 56 across (the boss 92): keep this about 3 stop widths or more, so neighbouring floors never touch and links stay clear of other stops.")]
        private float floorSpacing = 170f;

        [SerializeField, Min(0f), Tooltip("Points from the top edge of the map to the boss's centre.")]
        private float topMargin = 80f;

        [SerializeField, Min(100f), Tooltip("Points from floor 1 down to the start point where the first links begin. Keep it near the floor spacing, so the first links do not run through the other stops of floor 1.")]
        private float startDistance = 170f;

        [SerializeField, Min(0f), Tooltip("Points from the start point to the bottom edge of the map.")]
        private float bottomMargin = 40f;

        [SerializeField, Min(0f), Tooltip("The most a stop is nudged sideways (each stop has its own fixed nudge), so the map does not look like a grid.")]
        private float jitterX = 16f;

        [SerializeField, Min(0f), Tooltip("The most a stop is nudged up or down. Keep it small: neighbouring floors must still have clear space between them.")]
        private float jitterY = 8f;

        public float Width => width;
        public float SideMargin => sideMargin;
        public float FloorSpacing => floorSpacing;
        public float TopMargin => topMargin;
        public float StartDistance => startDistance;
        public float BottomMargin => bottomMargin;
        public float JitterX => jitterX;
        public float JitterY => jitterY;
    }
}
