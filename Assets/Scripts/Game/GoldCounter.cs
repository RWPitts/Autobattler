using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How the gold counter reacts when gold changes.</summary>
    [Serializable]
    public sealed class GoldCounterSettings
    {
        [SerializeField, Min(0f), Tooltip("Real seconds the gold number takes to count up or down to its new value.")]
        private float tickSeconds = 0.25f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the counter's flash lasts when the gold changes.")]
        private float flashSeconds = 0.2f;

        [SerializeField, Min(1f), Tooltip("How much bigger the counter swells in the flash (1.14 is 14 percent).")]
        private float flashScale = 1.14f;

        [SerializeField, Tooltip("The number's colour in the flash when gold goes up.")]
        private Color gainColor = new Color(0.5f, 1f, 0.55f, 1f);

        [SerializeField, Tooltip("The number's colour in the flash when gold goes down.")]
        private Color spendColor = new Color(1f, 0.45f, 0.4f, 1f);

        public float TickSeconds => tickSeconds;
        public float FlashSeconds => flashSeconds;
        public float FlashScale => flashScale;
        public Color GainColor => gainColor;
        public Color SpendColor => spendColor;
    }

    /// <summary>The gold number in the top bar: it counts to a new value and flashes green or red, and can be flashed again when a coin lands on it.</summary>
    public sealed class GoldCounter
    {
        private readonly Label label;
        private readonly GoldCounterSettings settings;
        private int target = -1;
        private int shown;
        private IVisualElementScheduledItem counting;
        private IVisualElementScheduledItem flashing;

        public GoldCounter(Label label, GoldCounterSettings settings)
        {
            this.label = label;
            this.settings = settings;
        }

        public VisualElement Element => label;

        /// <summary>Where the number is on the panel, for coins that fly to it.</summary>
        public Vector2 Center => label.worldBound.center;

        /// <summary>Shows a gold amount. The first call just sets it; later changes count up or down and flash.</summary>
        public void Show(int gold)
        {
            if (gold == target)
            {
                return;
            }

            bool isFirst = target < 0;
            bool isGain = gold > target;
            int from = shown;
            target = gold;
            counting?.Pause();
            if (isFirst || settings.TickSeconds <= 0f)
            {
                SetNumber(gold);
                return;
            }

            counting = PanelTween.Run(label, settings.TickSeconds, progress => SetNumber(Mathf.RoundToInt(Mathf.Lerp(from, gold, progress))));
            Flash(isGain ? settings.GainColor : settings.SpendColor);
        }

        /// <summary>A gain-coloured flash without a change of number: a coin has landed.</summary>
        public void FlashGain()
        {
            Flash(settings.GainColor);
        }

        private void Flash(Color color)
        {
            flashing?.Pause();
            label.style.color = color;
            flashing = PanelTween.Run(
                label,
                settings.FlashSeconds,
                progress => label.style.scale = new Scale(Vector3.one * Mathf.Lerp(1f, settings.FlashScale, Mathf.Sin(progress * Mathf.PI))),
                () =>
                {
                    label.style.color = StyleKeyword.Null;
                    label.style.scale = StyleKeyword.Null;
                });
        }

        private void SetNumber(int gold)
        {
            shown = gold;
            label.text = GameText.Format("gold.label", gold);
        }
    }
}
