using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The screen-wide look of sudden death: on the first pulse of a fight a "Sudden death!" banner slams in and fades, and
    /// from then on a red tint creeps in from the screen's edges, a little deeper with every pulse and flaring a moment at
    /// each. The numbers, sound and shake of a pulse come from <see cref="BattleEffects"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SuddenDeathView : MonoBehaviour
    {
        [SerializeField, Tooltip("The playback whose speed (1x, 2x, 4x) shortens each pulse's flare.")]
        private BattlePlayback playback;

        [Header("Banner")]
        [SerializeField, Min(0.01f), Tooltip("Real seconds the banner takes to slam down to its size.")]
        private float slamSeconds = 0.22f;

        [SerializeField, Min(1f), Tooltip("How many times its size the banner starts at before it slams down.")]
        private float slamScale = 2.6f;

        [SerializeField, Min(0f), Tooltip("Real seconds the banner stays before it fades.")]
        private float holdSeconds = 0.9f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the banner takes to fade out.")]
        private float fadeSeconds = 0.45f;

        [Header("Edge tint")]
        [SerializeField, Tooltip("The colour of the tint creeping in from the screen's edges.")]
        private Color tintColor = new Color(0.75f, 0.05f, 0.1f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("Opacity of the edge tint after the first pulse.")]
        private float firstPulseOpacity = 0.3f;

        [SerializeField, Range(0f, 1f), Tooltip("How much more opaque the edge tint gets with each later pulse.")]
        private float opacityPerPulse = 0.05f;

        [SerializeField, Range(0f, 1f), Tooltip("The edge tint never gets more opaque than this.")]
        private float maxOpacity = 0.8f;

        [SerializeField, Range(0f, 1f), Tooltip("How much more opaque the edge tint flares for a moment at each pulse.")]
        private float flareOpacity = 0.25f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a flare takes to settle at 1x speed; at 2x and 4x it is that much shorter, so it fits between pulses.")]
        private float flareSeconds = 0.4f;

        private VisualElement vignette;
        private Label banner;
        private IVisualElementScheduledItem bannerTween;
        private IVisualElementScheduledItem flareTween;
        private int pulses;

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            vignette = root.Q("sudden-death-vignette");
            vignette.style.unityBackgroundImageTintColor = tintColor;
            banner = root.Q<Label>("sudden-death-banner");
            banner.text = GameText.Get("battle.sudden_death");
            Clear();
        }

        /// <summary>A pulse of sudden death: the first one of a fight brings the banner.</summary>
        public void Pulse()
        {
            pulses++;
            if (pulses == 1)
            {
                ShowBanner();
            }

            float settled = Mathf.Min(maxOpacity, firstPulseOpacity + opacityPerPulse * (pulses - 1));
            float flared = Mathf.Min(1f, settled + flareOpacity);
            vignette.style.display = DisplayStyle.Flex;
            flareTween?.Pause();
            flareTween = PanelTween.Run(vignette, flareSeconds / Mathf.Max(playback.Speed, 1f), progress => vignette.style.opacity = Mathf.Lerp(flared, settled, Easing.OutCubic(progress)));
        }

        /// <summary>Takes the banner and the tint away (a replay, or the fight leaving the screen).</summary>
        public void Clear()
        {
            pulses = 0;
            bannerTween?.Pause();
            flareTween?.Pause();
            if (vignette == null)
            {
                return;
            }

            vignette.style.display = DisplayStyle.None;
            vignette.style.opacity = 0f;
            banner.style.display = DisplayStyle.None;
        }

        private void ShowBanner()
        {
            banner.style.display = DisplayStyle.Flex;
            float total = slamSeconds + holdSeconds + fadeSeconds;
            bannerTween?.Pause();
            bannerTween = PanelTween.Run(
                banner,
                total,
                progress =>
                {
                    float time = progress * total;
                    float slam = Mathf.Clamp01(time / slamSeconds);
                    float scale = Mathf.Lerp(slamScale, 1f, Easing.OutCubic(slam));
                    banner.style.scale = new Scale(new Vector2(scale, scale));
                    float fade = Mathf.Clamp01((time - slamSeconds - holdSeconds) / fadeSeconds);
                    banner.style.opacity = Mathf.Min(slam * 2f, 1f) * (1f - fade);
                },
                () => banner.style.display = DisplayStyle.None);
        }
    }
}
