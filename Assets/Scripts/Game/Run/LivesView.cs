using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The lengths, strengths and colours of the lives feedback: a heart breaking, a heart refilling.</summary>
    [Serializable]
    public sealed class LivesFeedbackSettings
    {
        [Header("A heart breaks")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the two halves of a broken heart take to fall away and fade.")]
        private float breakSeconds = 0.6f;

        [SerializeField, Min(0f), Tooltip("Pixels each half drifts sideways while it falls.")]
        private float halfDriftPixels = 46f;

        [SerializeField, Min(0f), Tooltip("Pixels each half falls.")]
        private float halfFallPixels = 90f;

        [SerializeField, Min(0f), Tooltip("Degrees each half turns while it falls.")]
        private float halfSpinDegrees = 38f;

        [SerializeField, Min(0), Tooltip("Shards thrown out of the heart.")]
        private int shardCount = 12;

        [SerializeField, Min(0f), Tooltip("Pixels per second of the fastest shard.")]
        private float shardSpeed = 280f;

        [SerializeField, Min(1f), Tooltip("Pixels across of a shard.")]
        private float shardSize = 9f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a shard lasts.")]
        private float shardSeconds = 0.65f;

        [SerializeField, Tooltip("The colour of the shards.")]
        private Color shardColor = new Color(0.95f, 0.3f, 0.35f, 1f);

        [SerializeField, Min(0f), Tooltip("Pixels the screen wobbles sideways when a life is lost.")]
        private float shakePixels = 12f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds the wobble lasts.")]
        private float shakeSeconds = 0.4f;

        [Header("A heart refills")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the refilled heart takes to pop in.")]
        private float refillPopSeconds = 0.4f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the refilled heart swells before it settles.")]
        private float refillOvershoot = 1.6f;

        [SerializeField, Min(0), Tooltip("Sparkles thrown out of the refilled heart.")]
        private int sparkleCount = 14;

        [SerializeField, Min(0f), Tooltip("Pixels per second of the fastest sparkle.")]
        private float sparkleSpeed = 200f;

        [SerializeField, Min(1f), Tooltip("Pixels across of a sparkle.")]
        private float sparkleSize = 8f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a sparkle lasts.")]
        private float sparkleSeconds = 0.7f;

        [SerializeField, Tooltip("The colour of the sparkles and the ring.")]
        private Color sparkleColor = new Color(1f, 0.9f, 0.55f, 1f);

        [SerializeField, Min(1f), Tooltip("Pixels across the ring grows to.")]
        private float ringSize = 110f;

        [Header("Several hearts at once")]
        [SerializeField, Min(0f), Tooltip("Real seconds between one heart and the next when more than one changes.")]
        private float staggerSeconds = 0.14f;

        public float BreakSeconds => breakSeconds;
        public float HalfDriftPixels => halfDriftPixels;
        public float HalfFallPixels => halfFallPixels;
        public float HalfSpinDegrees => halfSpinDegrees;
        public int ShardCount => shardCount;
        public float ShardSpeed => shardSpeed;
        public float ShardSize => shardSize;
        public float ShardSeconds => shardSeconds;
        public Color ShardColor => shardColor;
        public float ShakePixels => shakePixels;
        public float ShakeSeconds => shakeSeconds;
        public float RefillPopSeconds => refillPopSeconds;
        public float RefillOvershoot => refillOvershoot;
        public int SparkleCount => sparkleCount;
        public float SparkleSpeed => sparkleSpeed;
        public float SparkleSize => sparkleSize;
        public float SparkleSeconds => sparkleSeconds;
        public Color SparkleColor => sparkleColor;
        public float RingSize => ringSize;
        public float StaggerSeconds => staggerSeconds;
    }

    /// <summary>
    /// A row of hearts, one per life. <see cref="Show"/> sets it at once; <see cref="Update"/> plays the change: a lost
    /// life breaks its heart in two (the halves fall, shards fly, a crack sound, the screen wobbles) and a regained one
    /// refills and sparkles. A view made without effects only ever sets the row.
    /// </summary>
    public sealed class LivesView
    {
        private const string EMPTY_CLASS = "heart--empty";
        private const string HEART_CLASS = "heart";
        private const string HALF_CLASS = "heart-half";
        private const string LEFT_CLASS = "heart-half--left";
        private const string RIGHT_CLASS = "heart-half--right";
        private const float RING_SECONDS = 0.5f;
        private const float RING_THICKNESS = 4f;

        private readonly VisualElement container;
        private readonly List<VisualElement> hearts = new List<VisualElement>();
        private readonly LivesFeedbackSettings settings;
        private readonly PanelEffects effects;
        private readonly SoundPlayer sounds;
        private readonly VisualElement shakeTarget;
        private int shown = -1;

        /// <summary>A row that only ever shows a number of lives (no effects).</summary>
        public LivesView(VisualElement container, int maxLives)
            : this(container, maxLives, null, null, null, null)
        {
        }

        /// <param name="effects">Draws the halves, shards and sparkles; null for a row that never animates.</param>
        /// <param name="shakeTarget">The element that wobbles when a life is lost; null for none.</param>
        public LivesView(VisualElement container, int maxLives, LivesFeedbackSettings settings, PanelEffects effects, SoundPlayer sounds, VisualElement shakeTarget)
        {
            this.container = container;
            this.settings = settings;
            this.effects = effects;
            this.sounds = sounds;
            this.shakeTarget = shakeTarget;
            for (int i = 0; i < maxLives; i++)
            {
                var heart = new VisualElement { pickingMode = PickingMode.Ignore };
                heart.AddToClassList(HEART_CLASS);
                container.Add(heart);
                hearts.Add(heart);
            }
        }

        /// <summary>The lives the row shows.</summary>
        public int Shown => shown;

        /// <summary>Shows this many lives at once, with no effects.</summary>
        public void Show(int lives)
        {
            shown = lives;
            for (int i = 0; i < hearts.Count; i++)
            {
                hearts[i].EnableInClassList(EMPTY_CLASS, i >= lives);
            }
        }

        /// <summary>Shows this many lives. The first call just sets the row; after that a change is played.</summary>
        public void Update(int lives)
        {
            if (shown < 0 || effects == null || lives == shown)
            {
                Show(lives);
                return;
            }

            int before = shown;
            shown = lives;
            if (lives < before)
            {
                PlayLost(lives, before);
            }
            else
            {
                PlayGained(before, lives);
            }
        }

        private void PlayLost(int lives, int before)
        {
            sounds?.Play(SoundCue.LifeLost);
            if (shakeTarget != null)
            {
                PanelMotion.Shake(shakeTarget, settings.ShakeSeconds, settings.ShakePixels);
            }

            int order = 0;
            for (int i = before - 1; i >= lives; i--)
            {
                int index = i;
                long delay = (long)(order * settings.StaggerSeconds * 1000f);
                container.schedule.Execute(() => BreakHeart(index)).StartingIn(delay);
                order++;
            }
        }

        private void BreakHeart(int index)
        {
            VisualElement heart = hearts[index];
            Rect area = heart.worldBound;
            heart.EnableInClassList(EMPTY_CLASS, true);
            effects.Burst(area.center, settings.ShardColor, settings.ShardCount, settings.ShardSpeed, settings.ShardSize, settings.ShardSeconds);
            Fall(area, LEFT_CLASS, -1f);
            Fall(area, RIGHT_CLASS, 1f);
        }

        /// <summary>One half of a broken heart: drifts to its side, falls, turns and fades.</summary>
        private void Fall(Rect area, string sideClass, float side)
        {
            var half = new VisualElement { pickingMode = PickingMode.Ignore };
            half.AddToClassList(HALF_CLASS);
            half.AddToClassList(sideClass);
            half.style.left = area.x;
            half.style.top = area.y;
            half.style.width = area.width;
            half.style.height = area.height;
            effects.Adopt(half);
            PanelTween.Run(
                half,
                settings.BreakSeconds,
                progress =>
                {
                    half.style.translate = new Translate(side * settings.HalfDriftPixels * progress, settings.HalfFallPixels * progress * progress);
                    half.style.rotate = new Rotate(new Angle(side * settings.HalfSpinDegrees * progress, AngleUnit.Degree));
                    half.style.opacity = 1f - progress;
                },
                () => effects.Discard(half));
        }

        private void PlayGained(int before, int lives)
        {
            sounds?.Play(SoundCue.LifeGained);
            int order = 0;
            for (int i = before; i < lives; i++)
            {
                int index = i;
                long delay = (long)(order * settings.StaggerSeconds * 1000f);
                container.schedule.Execute(() => RefillHeart(index)).StartingIn(delay);
                order++;
            }
        }

        private void RefillHeart(int index)
        {
            VisualElement heart = hearts[index];
            heart.EnableInClassList(EMPTY_CLASS, false);
            PanelMotion.Pop(heart, settings.RefillPopSeconds, settings.RefillOvershoot);
            Vector2 center = heart.worldBound.center;
            effects.Burst(center, settings.SparkleColor, settings.SparkleCount, settings.SparkleSpeed, settings.SparkleSize, settings.SparkleSeconds);
            effects.Ring(center, heart.worldBound.width, settings.RingSize, settings.SparkleColor, RING_SECONDS, RING_THICKNESS);
        }
    }
}
