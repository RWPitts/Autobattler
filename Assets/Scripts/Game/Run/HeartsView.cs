using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The lengths, strengths and colours of the hearts feedback: the counter dipping when hearts are spent and swelling when they come back.</summary>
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

        public float DipSeconds => dipSeconds;
        public float DipScale => dipScale;
        public int ShardCount => shardCount;
        public float ShardSpeed => shardSpeed;
        public float ShardSize => shardSize;
        public float ShardSeconds => shardSeconds;
        public Color ShardColor => shardColor;
        public float SwellSeconds => swellSeconds;
        public float SwellScale => swellScale;
        public int SparkleCount => sparkleCount;
        public float SparkleSpeed => sparkleSpeed;
        public float SparkleSize => sparkleSize;
        public float SparkleSeconds => sparkleSeconds;
        public Color SparkleColor => sparkleColor;
        public float RingSize => ringSize;
    }

    /// <summary>
    /// A heart icon with the number of hearts beside it, in a chip. <see cref="Show"/> sets the number at once;
    /// <see cref="Update"/> plays the change: spent hearts dip the counter and throw a few shards, hearts that come back make it
    /// swell and sparkle. A view made without effects only ever sets the number.
    /// </summary>
    public sealed class HeartsView
    {
        private const string ROW_CLASS = "hearts-row";
        private const string ICON_CLASS = "hearts-icon";
        private const string COUNT_CLASS = "hearts-count";
        private const float RING_SECONDS = 0.5f;
        private const float RING_THICKNESS = 4f;
        private const float EFFECT_UNIT_ICONS = 2f;

        private readonly VisualElement row;
        private readonly VisualElement icon;
        private readonly Label count;
        private readonly HeartsFeedbackSettings settings;
        private readonly PanelEffects effects;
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

            bool isSpent = hearts < shown;
            Show(hearts);
            if (isSpent)
            {
                PlaySpent();
            }
            else
            {
                PlayGained();
            }
        }

        private void PlaySpent()
        {
            PanelMotion.Pulse(row, settings.DipSeconds, settings.DipScale);
            effects.Burst(icon.worldBound.center, settings.ShardColor, settings.ShardCount, settings.ShardSpeed, settings.ShardSize, settings.ShardSeconds);
        }

        private void PlayGained()
        {
            PanelMotion.Pulse(row, settings.SwellSeconds, settings.SwellScale);
            Vector2 center = icon.worldBound.center;
            effects.Burst(center, settings.SparkleColor, settings.SparkleCount, settings.SparkleSpeed, settings.SparkleSize, settings.SparkleSeconds);
            effects.Ring(center, icon.worldBound.width, settings.RingSize, settings.SparkleColor, RING_SECONDS, RING_THICKNESS);
            effects.Play(EffectNames.HEARTS, center, icon.worldBound.width * EFFECT_UNIT_ICONS);
        }
    }
}
