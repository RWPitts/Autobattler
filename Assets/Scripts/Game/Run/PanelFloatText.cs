using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>A short text that rises from a point and fades ("+4 XP"), drawn in the effects layer on real time.</summary>
    public sealed class PanelFloatText
    {
        private const string DEFAULT_STYLE_CLASS = "float-text";

        private readonly PanelEffects effects;
        private readonly float riseSeconds;
        private readonly float risePixels;
        private readonly string styleClass;
        private readonly string modifierClass;

        /// <param name="styleClass">The USS class of the text (the default one is in Prep.uss).</param>
        /// <param name="modifierClass">A second USS class added over the first (a smaller size, say), or null.</param>
        public PanelFloatText(PanelEffects effects, float riseSeconds, float risePixels, string styleClass = DEFAULT_STYLE_CLASS, string modifierClass = null)
        {
            this.modifierClass = modifierClass;
            this.effects = effects;
            this.riseSeconds = riseSeconds;
            this.risePixels = risePixels;
            this.styleClass = styleClass;
        }

        /// <summary>Shows the text rising from <paramref name="center"/>; returns its label, for a caller that pops it too.</summary>
        public Label Show(Vector2 center, string text, Color color)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(styleClass);
            if (modifierClass != null)
            {
                label.AddToClassList(modifierClass);
            }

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
            return label;
        }
    }
}
