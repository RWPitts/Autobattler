using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>How a unit arrives on a bench slot or board cell, and how a drag marks where it would land.</summary>
    [Serializable]
    public sealed class PlacementSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds a bought unit takes to pop into its bench slot (it grows from nothing to a bit too big, then settles).")]
        private float popSeconds = 0.25f;

        [SerializeField, Min(1f), Tooltip("How big a popping unit gets at the peak (1.1 is 10 percent bigger than its size).")]
        private float popOvershoot = 1.1f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the landing squash of a moved unit lasts.")]
        private float squashSeconds = 0.18f;

        [SerializeField, Range(0f, 0.5f), Tooltip("How much a landing unit squashes: wider and shorter by this share (0.2 is 20 percent).")]
        private float squashAmount = 0.2f;

        [SerializeField, Tooltip("Colour of the cell or slot under a dragged unit when it may be dropped there.")]
        private Color allowedColor = new Color(0.47f, 0.88f, 0.59f, 1f);

        [SerializeField, Tooltip("Colour of the cell or slot under a dragged unit when it may not be dropped there.")]
        private Color deniedColor = new Color(1f, 0.38f, 0.38f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How see-through the fill of the highlight is (0 is no fill, only the outline).")]
        private float highlightFillAlpha = 0.25f;

        public float PopSeconds => popSeconds;
        public float PopOvershoot => popOvershoot;
        public float SquashSeconds => squashSeconds;
        public float SquashAmount => squashAmount;
        public float HighlightFillAlpha => highlightFillAlpha;

        public Color HighlightColor(bool isAllowed)
        {
            return isAllowed ? allowedColor : deniedColor;
        }

        /// <summary>The highlight colour with the fill's see-through alpha, for the inside of the cell or slot.</summary>
        public Color HighlightFill(bool isAllowed)
        {
            Color color = HighlightColor(isAllowed);
            color.a = highlightFillAlpha;
            return color;
        }
    }
}
