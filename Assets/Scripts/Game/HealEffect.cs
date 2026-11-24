using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>How healing a Wounded unit looks: a green flash over the unit and a few green sparkles.</summary>
    [Serializable]
    public sealed class HealFeedbackSettings
    {
        [SerializeField, Min(0.05f), Tooltip("Real seconds the green flash over the healed unit lasts.")]
        private float flashSeconds = 0.45f;

        [SerializeField, Tooltip("The colour of the flash over the healed unit.")]
        private Color flashColor = new Color(0.3f, 1f, 0.5f, 0.6f);

        [SerializeField, Min(0), Tooltip("Sparkles thrown out of the healed unit.")]
        private int sparkleCount = 12;

        [SerializeField, Min(0f), Tooltip("Pixels per second of the fastest sparkle.")]
        private float sparkleSpeed = 180f;

        [SerializeField, Min(1f), Tooltip("Pixels across of a sparkle.")]
        private float sparkleSize = 8f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a sparkle lasts.")]
        private float sparkleSeconds = 0.6f;

        public float FlashSeconds => flashSeconds;
        public Color FlashColor => flashColor;
        public int SparkleCount => sparkleCount;
        public float SparkleSpeed => sparkleSpeed;
        public float SparkleSize => sparkleSize;
        public float SparkleSeconds => sparkleSeconds;
    }

    /// <summary>A healed unit flashes green with a few sparkles. The sound and the hearts counter's dip are played by the screen around it.</summary>
    public sealed class HealEffect
    {
        private readonly PanelEffects effects;
        private readonly HealFeedbackSettings settings;

        public HealEffect(PanelEffects effects, HealFeedbackSettings settings)
        {
            this.effects = effects;
            this.settings = settings;
        }

        /// <param name="area">Where the unit stands, on the panel.</param>
        public void Play(Rect area)
        {
            effects.Flash(area, settings.FlashColor, settings.FlashSeconds);
            effects.Burst(area.center, settings.FlashColor, settings.SparkleCount, settings.SparkleSpeed, settings.SparkleSize, settings.SparkleSeconds);
            effects.Play(EffectNames.HEAL, area.center, area.width);
            effects.Play(EffectNames.HEART_BUFF, area.center, area.width);
        }
    }
}
