using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The lengths, strengths and colours of the hearts feedback: the counter dipping and shaking when hearts are spent and swelling when they come back, with the change floating up beside it.</summary>
    [Serializable]
    public sealed class HeartsFeedbackSettings
    {
        [Header("Hearts are spent")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the counter takes to dip and come back when hearts are spent.")]
        private float dipSeconds = 0.4f;

        [SerializeField, Range(0.3f, 1f), Tooltip("How small the counter gets when hearts are spent (1 is no dip).")]
        private float dipScale = 0.7f;

        [SerializeField, Min(0), Tooltip("Shards thrown out of the heart when hearts are spent.")]
        private int shardCount = 8;

        [SerializeField, Min(0f), Tooltip("Pixels per second of the fastest shard.")]
        private float shardSpeed = 170f;

        [SerializeField, Min(1f), Tooltip("Pixels across of a shard.")]
        private float shardSize = 7f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a shard lasts.")]
        private float shardSeconds = 0.5f;

        [SerializeField, Tooltip("The colour of the shards.")]
        private Color shardColor = new Color(0.95f, 0.3f, 0.35f, 1f);

        [SerializeField, Min(0.01f), Tooltip("Real seconds the counter shakes when hearts are spent.")]
        private float shakeSeconds = 0.3f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, the counter shakes sideways when hearts are spent.")]
        private float shakePixels = 7f;

        [Header("Hearts come back")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the counter takes to swell and settle when hearts are gained.")]
        private float swellSeconds = 0.45f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the counter swells when hearts are gained.")]
        private float swellScale = 1.5f;

        [SerializeField, Min(0), Tooltip("Sparkles thrown out of the heart when hearts are gained.")]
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

        [Header("The change floating up")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the \"+N\" or \"-N\" over the counter takes to rise and fade.")]
        private float floatSeconds = 0.9f;

        [SerializeField, Min(0f), Tooltip("Pixels the \"+N\" or \"-N\" rises.")]
        private float floatPixels = 50f;

        [SerializeField, Tooltip("Colour of the \"-N\" when hearts are spent.")]
        private Color spentTextColor = new Color(1f, 0.4f, 0.45f, 1f);

        [SerializeField, Tooltip("Colour of the \"+N\" when hearts are gained.")]
        private Color gainedTextColor = new Color(1f, 0.88f, 0.5f, 1f);

        public float DipSeconds => dipSeconds;
        public float DipScale => dipScale;
        public int ShardCount => shardCount;
        public float ShardSpeed => shardSpeed;
        public float ShardSize => shardSize;
        public float ShardSeconds => shardSeconds;
        public Color ShardColor => shardColor;
        public float ShakeSeconds => shakeSeconds;
        public float ShakePixels => shakePixels;
        public float SwellSeconds => swellSeconds;
        public float SwellScale => swellScale;
        public int SparkleCount => sparkleCount;
        public float SparkleSpeed => sparkleSpeed;
        public float SparkleSize => sparkleSize;
        public float SparkleSeconds => sparkleSeconds;
        public Color SparkleColor => sparkleColor;
        public float RingSize => ringSize;
        public float FloatSeconds => floatSeconds;
        public float FloatPixels => floatPixels;
        public Color SpentTextColor => spentTextColor;
        public Color GainedTextColor => gainedTextColor;
    }

    /// <summary>
    /// A heart icon with the number of hearts beside it, in a chip. <see cref="Show"/> sets the number at once;
    /// <see cref="Update"/> plays the change: spent hearts dip and shake the counter and throw a few shards, hearts that come back
    /// make it swell and sparkle, and either way the change ("-2", "+1") floats up over it. A view made without effects only
    /// ever sets the number.
    /// </summary>
    public sealed class HeartsView
    {
        private const string ROW_CLASS = "hearts-row";
        private const string ICON_CLASS = "hearts-icon";
        private const string COUNT_CLASS = "hearts-count";
        private const float RING_SECONDS = 0.5f;
        private const float RING_THICKNESS = 4f;
        private const float EFFECT_UNIT_ICONS = 2f;
        private const string FLOAT_CLASS = "hearts-float";

        private readonly VisualElement row;
        private readonly VisualElement icon;
        private readonly Label count;
        private readonly HeartsFeedbackSettings settings;
        private readonly PanelEffects effects;
        private readonly PanelFloatText floatText;
        private int shown = -1;

        /// <summary>A counter that only ever shows a number of hearts (no effects).</summary>
        public HeartsView(VisualElement container)
            : this(container, null, null)
        {
        }

        /// <param name="container">The chip the counter is built in.</param>
        /// <param name="effects">Draws the shards and sparkles; null for a counter that never animates.</param>
        public HeartsView(VisualElement container, HeartsFeedbackSettings settings, PanelEffects effects)
        {
            this.settings = settings;
            this.effects = effects;
            if (effects != null)
            {
                floatText = new PanelFloatText(effects, settings.FloatSeconds, settings.FloatPixels, FLOAT_CLASS);
            }

            row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList(ROW_CLASS);
            icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList(ICON_CLASS);
            count = new Label { pickingMode = PickingMode.Ignore };
            count.AddToClassList(COUNT_CLASS);
            row.Add(icon);
            row.Add(count);
            container.Add(row);
        }

        /// <summary>The whole counter, for an effect that needs its place on the panel.</summary>
        public VisualElement Element => row;

        /// <summary>Shows this many hearts at once, with no effects.</summary>
        public void Show(int hearts)
        {
            shown = hearts;
            count.text = hearts.ToString();
        }

        /// <summary>Shows this many hearts. The first call just sets the number; after that a change is played.</summary>
        public void Update(int hearts)
        {
            if (shown < 0 || effects == null || hearts == shown)
            {
                Show(hearts);
                return;
            }

            int change = hearts - shown;
            Show(hearts);
            if (change < 0)
            {
                PlaySpent(-change);
            }
            else
            {
                PlayGained(change);
            }
        }

        private void PlaySpent(int spent)
        {
            PanelMotion.Pulse(row, settings.DipSeconds, settings.DipScale);
            PanelMotion.Shake(row, settings.ShakeSeconds, settings.ShakePixels);
            effects.Burst(icon.worldBound.center, settings.ShardColor, settings.ShardCount, settings.ShardSpeed, settings.ShardSize, settings.ShardSeconds);
            floatText.Show(FloatPoint(), GameText.Format("hearts.spent", spent), settings.SpentTextColor);
        }

        private void PlayGained(int gained)
        {
            PanelMotion.Pulse(row, settings.SwellSeconds, settings.SwellScale);
            floatText.Show(FloatPoint(), GameText.Format("hearts.gained", gained), settings.GainedTextColor);
            Vector2 center = icon.worldBound.center;
            effects.Burst(center, settings.SparkleColor, settings.SparkleCount, settings.SparkleSpeed, settings.SparkleSize, settings.SparkleSeconds);
            effects.Ring(center, icon.worldBound.width, settings.RingSize, settings.SparkleColor, RING_SECONDS, RING_THICKNESS);
            effects.Play(EffectNames.HEARTS, center, icon.worldBound.width * EFFECT_UNIT_ICONS);
        }

        /// <summary>Where the change starts to float up: over the middle of the counter.</summary>
        private Vector2 FloatPoint()
        {
            return row.worldBound.center;
        }
    }
}
