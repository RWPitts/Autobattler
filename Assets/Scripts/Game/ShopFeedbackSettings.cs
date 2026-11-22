using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>How the shop row reacts to a reroll and to freezing.</summary>
    [Serializable]
    public sealed class ShopFeedbackSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds one card takes to slide out or in on a reroll.")]
        private float slideSeconds = 0.2f;

        [SerializeField, Min(0f), Tooltip("Real seconds between one card starting its slide and the next one starting.")]
        private float staggerSeconds = 0.05f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, a card slides: out to the left, and in from the right.")]
        private float slideDistance = 90f;

        [SerializeField, Tooltip("The fill colour of a card while the shop is frozen.")]
        private Color frostFill = new Color(0.17f, 0.3f, 0.45f, 1f);

        [SerializeField, Tooltip("The border colour of a card while the shop is frozen.")]
        private Color frostBorder = new Color(0.75f, 0.92f, 1f, 1f);

        [SerializeField, Tooltip("The colour of the sparkles that burst off the cards when the shop freezes.")]
        private Color frostSparkle = new Color(0.8f, 0.95f, 1f, 1f);

        [SerializeField, Min(0), Tooltip("How many sparkles burst off each card when the shop freezes.")]
        private int frostSparkleCount = 6;

        [SerializeField, Min(0f), Tooltip("How fast the sparkles start, in pixels per second.")]
        private float frostSparkleSpeed = 260f;

        [SerializeField, Min(2f), Tooltip("Size of a sparkle in pixels.")]
        private float frostSparkleSize = 12f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a sparkle lives.")]
        private float frostSparkleSeconds = 0.35f;

        [SerializeField, Min(1f), Tooltip("How much bigger the Freeze button swells when it is switched (1.12 is 12 percent).")]
        private float buttonPopScale = 1.12f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the swell of a switched button lasts, for Freeze, Reroll and Buy XP.")]
        private float buttonPopSeconds = 0.2f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the merge badge on a shop card takes to pop in when buying that card would complete a merge.")]
        private float badgePopSeconds = 0.25f;

        [SerializeField, Min(1f), Tooltip("How big the merge badge gets at the peak of its pop (1.4 is 40 percent bigger).")]
        private float badgePopOvershoot = 1.4f;

        public float SlideSeconds => slideSeconds;
        public float StaggerSeconds => staggerSeconds;
        public float SlideDistance => slideDistance;
        public Color FrostFill => frostFill;
        public Color FrostBorder => frostBorder;
        public Color FrostSparkle => frostSparkle;
        public int FrostSparkleCount => frostSparkleCount;
        public float FrostSparkleSpeed => frostSparkleSpeed;
        public float FrostSparkleSize => frostSparkleSize;
        public float FrostSparkleSeconds => frostSparkleSeconds;
        public float ButtonPopScale => buttonPopScale;
        public float ButtonPopSeconds => buttonPopSeconds;
        public float BadgePopSeconds => badgePopSeconds;
        public float BadgePopOvershoot => badgePopOvershoot;
    }
}
