using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How a released unit leaves.</summary>
    [Serializable]
    public sealed class ReleaseFeedbackSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds the released unit takes to shrink away and fade.")]
        private float dissolveSeconds = 0.2f;

        public float DissolveSeconds => dissolveSeconds;
    }

    /// <summary>A released unit shrinks away and fades where it stood.</summary>
    public sealed class ReleaseEffect
    {
        private readonly PanelEffects effects;
        private readonly ReleaseFeedbackSettings settings;

        public ReleaseEffect(PanelEffects effects, ReleaseFeedbackSettings settings)
        {
            this.effects = effects;
            this.settings = settings;
        }

        /// <param name="area">Where the unit stood, on the panel.</param>
        /// <param name="sprite">The unit's shape.</param>
        /// <param name="tint">The unit's colour.</param>
        public void Play(Rect area, Sprite sprite, Color tint)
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
        }
    }
}
