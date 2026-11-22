using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How the XP bar fills and flashes.</summary>
    [Serializable]
    public sealed class XpBarSettings
    {
        [SerializeField, Min(0f), Tooltip("Real seconds the bar takes to fill to a new amount.")]
        private float fillSeconds = 0.25f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the bar's flash lasts.")]
        private float flashSeconds = 0.25f;

        [SerializeField, Tooltip("The colour the bar flashes to when XP is bought or a level is gained.")]
        private Color flashColor = new Color(1f, 1f, 1f, 1f);

        public float FillSeconds => fillSeconds;
        public float FlashSeconds => flashSeconds;
        public Color FlashColor => flashColor;
    }

    /// <summary>
    /// The XP bar of the party level. It fills smoothly to a new amount; when the amount drops (a level was gained) it
    /// drops at once and waits for <see cref="PlayLevelUp"/> to show the fill to the top, the flash and the new start.
    /// </summary>
    public sealed class XpBar
    {
        private readonly VisualElement fill;
        private readonly XpBarSettings settings;
        private float target = -1f;
        private float shown;
        private float shownBeforeDrop;
        private IVisualElementScheduledItem filling;
        private IVisualElementScheduledItem flashing;

        public XpBar(VisualElement fill, XpBarSettings settings)
        {
            this.fill = fill;
            this.settings = settings;
        }

        /// <summary>Shows how full the bar is (0 to 1).</summary>
        public void Show(float fraction)
        {
            if (Mathf.Approximately(fraction, target))
            {
                return;
            }

            bool isFirst = target < 0f;
            target = fraction;
            shownBeforeDrop = shown;
            filling?.Pause();
            if (isFirst || settings.FillSeconds <= 0f || fraction < shown)
            {
                SetWidth(fraction);
                return;
            }

            FillTo(fraction, null);
        }

        /// <summary>A short brightening of the bar.</summary>
        public void Flash()
        {
            flashing?.Pause();
            Color rest = fill.resolvedStyle.backgroundColor;
            flashing = PanelTween.Run(
                fill,
                settings.FlashSeconds,
                progress => fill.style.backgroundColor = Color.Lerp(settings.FlashColor, rest, progress),
                () => fill.style.backgroundColor = StyleKeyword.Null);
        }

        /// <summary>After a level-up: the bar fills to the top, flashes, and starts again from the new amount.</summary>
        public void PlayLevelUp()
        {
            filling?.Pause();
            float newFraction = target;
            SetWidth(shownBeforeDrop);
            FillTo(1f, () =>
            {
                Flash();
                SetWidth(0f);
                FillTo(newFraction, null);
            });
        }

        private void FillTo(float fraction, Action onDone)
        {
            float from = shown;
            filling = PanelTween.Run(
                fill,
                settings.FillSeconds,
                progress => SetWidth(Mathf.Lerp(from, fraction, Easing.OutCubic(progress))),
                onDone);
        }

        private void SetWidth(float fraction)
        {
            shown = fraction;
            fill.style.width = Length.Percent(100f * fraction);
        }
    }
}
