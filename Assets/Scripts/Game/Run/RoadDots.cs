using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>A row of dots drawn along a map road: their colour, size and spacing.</summary>
    [Serializable]
    public struct RoadDots
    {
        [SerializeField, Tooltip("The dots' colour (its alpha too).")]
        private Color color;

        [SerializeField, Min(0.1f), Tooltip("Points across of a dot.")]
        private float size;

        [SerializeField, Min(1f), Tooltip("Points along the road from one dot's centre to the next.")]
        private float spacing;

        public RoadDots(Color color, float size, float spacing)
        {
            this.color = color;
            this.size = size;
            this.spacing = spacing;
        }

        public Color Color => color;
        public float Size => size;
        public float Spacing => spacing;
    }
}
