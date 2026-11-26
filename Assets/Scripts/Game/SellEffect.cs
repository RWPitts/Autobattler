using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How a sold unit turns into coins that fly to the gold counter.</summary>
    [Serializable]
    public sealed class SellFeedbackSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds the sold unit takes to shrink away and fade.")]
        private float dissolveSeconds = 0.2f;

        [SerializeField, Range(1, 12), Tooltip("The most coins that fly out of a sold unit. A unit that sold for less gold sends fewer (but at least 2).")]
        private int maxCoins = 5;

        [SerializeField, Min(2f), Tooltip("Size of a coin in pixels.")]
        private float coinSize = 18f;

        [SerializeField, Tooltip("Colour of a coin.")]
        private Color coinColor = new Color(0.949f, 0.702f, 0.239f, 1f);

        [SerializeField, Min(0.05f), Tooltip("Real seconds a coin takes to fly to the gold counter.")]
        private float flySeconds = 0.35f;

        [SerializeField, Min(0f), Tooltip("Real seconds between one coin setting off and the next.")]
        private float staggerSeconds = 0.04f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, a coin's path bows sideways on its way.")]
        private float arcPixels = 70f;

        public float DissolveSeconds => dissolveSeconds;
        public int MaxCoins => maxCoins;
        public float CoinSize => coinSize;
        public Color CoinColor => coinColor;
        public float FlySeconds => flySeconds;
        public float StaggerSeconds => staggerSeconds;
        public float ArcPixels => arcPixels;
    }

    /// <summary>A sold unit dissolves where it stood and a few coins fly from it to the gold counter, flashing it as they land.</summary>
    public sealed class SellEffect
    {
        private readonly PanelEffects effects;
        private readonly GoldCounter gold;
        private readonly SellFeedbackSettings settings;

        public SellEffect(PanelEffects effects, GoldCounter gold, SellFeedbackSettings settings)
        {
            this.effects = effects;
            this.gold = gold;
            this.settings = settings;
        }

        /// <param name="area">Where the unit stood, on the panel.</param>
        /// <param name="sprite">The unit's shape.</param>
        /// <param name="tint">The unit's colour.</param>
        /// <param name="refund">The gold it sold for.</param>
        public void Play(Rect area, Sprite sprite, Color tint, int refund)
        {
            VisualElement ghost = effects.Ghost(area, sprite, tint);
            PanelTween.Run(
                ghost,
                settings.DissolveSeconds,
                progress =>
                {
                    ghost.style.scale = new Scale(Vector3.one * (1f - progress));
                    ghost.style.opacity = 1f - progress;
                },
                () => effects.Release(ghost));

            int coins = Mathf.Clamp(refund, 2, settings.MaxCoins);
            for (int i = 0; i < coins; i++)
            {
                effects.Fly(area.center, gold.Center, settings.CoinColor, settings.CoinSize, settings.FlySeconds, i * settings.StaggerSeconds, settings.ArcPixels, gold.FlashGain);
            }
        }
    }
}
