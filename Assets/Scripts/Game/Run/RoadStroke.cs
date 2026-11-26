using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One line drawn along a map road: its colour and width.</summary>
    [Serializable]
    public struct RoadStroke
    {
        [SerializeField, Tooltip("The line's colour (its alpha too).")]
        private Color color;

        [SerializeField, Min(0.1f), Tooltip("Points across of the line.")]
        private float width;

        public RoadStroke(Color color, float width)
        {
            this.color = color;
            this.width = width;
        }

        public Color Color => color;
        public float Width => width;
    }
}
