using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>A short text that rises from a point and fades ("+4 XP"), drawn in the effects layer on real time.</summary>
    public sealed class PanelFloatText
    {
        private const string STYLE_CLASS = "float-text";

        private readonly PanelEffects effects;
        private readonly float riseSeconds;
        private readonly float risePixels;

        public PanelFloatText(PanelEffects effects, float riseSeconds, float risePixels)
        {
            this.effects = effects;
            this.riseSeconds = riseSeconds;
            this.risePixels = risePixels;
        }

        public void Show(Vector2 center, string text, Color color)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(STYLE_CLASS);
            label.style.color = color;
            label.style.left = center.x;
            label.style.top = center.y;
            effects.Adopt(label);
            PanelTween.Run(
                label,
                riseSeconds,
                progress =>
                {
                    label.style.translate = new Translate(0f, -risePixels * Easing.OutCubic(progress));
                    label.style.opacity = 1f - Easing.InQuad(progress);
                },
                () => effects.Discard(label));
        }
    }
}
