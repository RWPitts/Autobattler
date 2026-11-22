using System;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How a merge looks: the copies pull together, then the merged unit bursts into place. A 3-star merge does the same, bigger.</summary>
    [Serializable]
    public sealed class MergeFeedbackSettings
    {
        [Header("Pull")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the copies take to pull together into the merged unit's place.")]
        private float pullSeconds = 0.3f;

        [SerializeField, Min(8f), Tooltip("Size in pixels of the copy that flies in from the shop card when the third copy was just bought.")]
        private float cardCopySize = 72f;

        [Header("Burst")]
        [SerializeField, Min(0.01f), Tooltip("Real seconds the flash over the merged unit's place lasts.")]
        private float flashSeconds = 0.25f;

        [SerializeField, Tooltip("Colour of the flash and the particles.")]
        private Color burstColor = new Color(1f, 0.92f, 0.5f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How opaque the flash over the merged unit's place is at its start (the burst colour's own alpha is multiplied by this).")]
        private float flashAlpha = 0.8f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the ring takes to grow and fade.")]
        private float ringSeconds = 0.3f;

        [SerializeField, Min(1f), Tooltip("Size in pixels the ring starts at.")]
        private float ringStartSize = 40f;

        [SerializeField, Min(1f), Tooltip("Size in pixels the ring grows to for a 2-star merge. A 3-star merge uses the 3-star multiplier below.")]
        private float ringEndSize = 190f;

        [SerializeField, Min(1f), Tooltip("Pixel thickness of the ring's line.")]
        private float ringThickness = 6f;

        [SerializeField, Min(1), Tooltip("How many particles burst out of a 2-star merge.")]
        private int particleCount = 14;

        [SerializeField, Min(0f), Tooltip("How fast the particles start, in pixels per second.")]
        private float particleSpeed = 420f;

        [SerializeField, Min(2f), Tooltip("Size of a particle in pixels.")]
        private float particleSize = 14f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a particle lives in a 2-star merge. A 3-star merge uses the 3-star multiplier below.")]
        private float particleSeconds = 0.45f;

        [Header("Star pips")]
        [SerializeField, Min(0.01f), Tooltip("Real seconds one star pip takes to pop in.")]
        private float pipPopSeconds = 0.2f;

        [SerializeField, Min(0f), Tooltip("Real seconds between one star pip starting to pop and the next.")]
        private float pipStaggerSeconds = 0.09f;

        [SerializeField, Min(1f), Tooltip("How big a star pip gets at the peak of its pop (1.5 is 50 percent bigger).")]
        private float pipOvershoot = 1.5f;

        [Header("3 stars")]
        [SerializeField, Min(1f), Tooltip("A 3-star merge's ring and particles are this many times bigger and more numerous than a 2-star merge's.")]
        private float threeStarMultiplier = 1.6f;

        [SerializeField, Min(0f), Tooltip("Strength of the camera shake of a 3-star merge, in world units.")]
        private float threeStarShake = 0.08f;

        [SerializeField, Min(0f), Tooltip("Strength of the shake of the prep screen's UI on a 3-star merge, in pixels.")]
        private float threeStarUiShakePixels = 8f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the UI shake of a 3-star merge lasts.")]
        private float threeStarUiShakeSeconds = 0.25f;

        public float PullSeconds => pullSeconds;
        public float CardCopySize => cardCopySize;
        public float FlashSeconds => flashSeconds;
        public Color BurstColor => burstColor;
        public float FlashAlpha => flashAlpha;
        public float RingSeconds => ringSeconds;
        public float RingStartSize => ringStartSize;
        public float RingEndSize => ringEndSize;
        public float RingThickness => ringThickness;
        public int ParticleCount => particleCount;
        public float ParticleSpeed => particleSpeed;
        public float ParticleSize => particleSize;
        public float ParticleSeconds => particleSeconds;
        public float PipPopSeconds => pipPopSeconds;
        public float PipStaggerSeconds => pipStaggerSeconds;
        public float PipOvershoot => pipOvershoot;
        public float ThreeStarMultiplier => threeStarMultiplier;
        public float ThreeStarShake => threeStarShake;
        public float ThreeStarUiShakePixels => threeStarUiShakePixels;
        public float ThreeStarUiShakeSeconds => threeStarUiShakeSeconds;
    }

    /// <summary>
    /// A merge as the player sees it: the copies pull together into the merged unit's place (the unit itself stays
    /// hidden until they arrive), then a flash, a ring, particles, a chime and the star pips popping in one by one.
    /// </summary>
    public sealed class MergeEffect
    {
        private readonly PanelEffects effects;
        private readonly SlotViews views;
        private readonly SoundPlayer sounds;
        private readonly ScreenShake shake;
        private readonly VisualElement shakeTarget;
        private readonly MergeFeedbackSettings settings;

        public MergeEffect(PanelEffects effects, SlotViews views, SoundPlayer sounds, ScreenShake shake, VisualElement shakeTarget, MergeFeedbackSettings settings)
        {
            this.effects = effects;
            this.views = views;
            this.sounds = sounds;
            this.shake = shake;
            this.shakeTarget = shakeTarget;
            this.settings = settings;
        }

        /// <param name="merge">What merged.</param>
        /// <param name="sprite">The unit's shape.</param>
        /// <param name="tint">The unit's colour.</param>
        /// <param name="boughtCardArea">Where the shop card the third copy came from is, or null when no copy was just bought.</param>
        public void Play(MergeInfo merge, Sprite sprite, Color tint, Rect? boughtCardArea)
        {
            Rect target = views.RectOf(merge.Target);
            views.SetHeld(merge.Target, true);

            foreach (Slot source in merge.Sources)
            {
                PullToward(effects.Ghost(views.RectOf(source), sprite, tint), target.center - views.RectOf(source).center);
            }

            if (boughtCardArea.HasValue && merge.IncludesBoughtCard)
            {
                Vector2 center = boughtCardArea.Value.center;
                var size = new Vector2(settings.CardCopySize, settings.CardCopySize);
                PullToward(effects.Ghost(new Rect(center - size * 0.5f, size), sprite, tint), target.center - center);
            }

            shakeTarget.schedule.Execute(() => Arrive(merge, target)).StartingIn((long)(settings.PullSeconds * 1000f));
        }

        private void PullToward(VisualElement ghost, Vector2 offset)
        {
            PanelTween.Run(
                ghost,
                settings.PullSeconds,
                progress =>
                {
                    Vector2 moved = offset * Easing.InQuad(progress);
                    ghost.style.translate = new Translate(moved.x, moved.y);
                },
                () => effects.Release(ghost));
        }

        private void Arrive(MergeInfo merge, Rect target)
        {
            bool isThreeStar = merge.StarLevel >= SimulationRules.MAX_STAR_LEVEL;
            float bigger = isThreeStar ? settings.ThreeStarMultiplier : 1f;

            views.SetHeld(merge.Target, false);
            views.Pop(merge.Target);
            views.PopStars(merge.Target, settings.PipStaggerSeconds, settings.PipPopSeconds, settings.PipOvershoot);

            Color flash = settings.BurstColor;
            flash.a *= settings.FlashAlpha;
            effects.Flash(target, flash, settings.FlashSeconds);
            effects.Ring(target.center, settings.RingStartSize, settings.RingEndSize * bigger, settings.BurstColor, settings.RingSeconds, settings.RingThickness);
            effects.Burst(target.center, settings.BurstColor, Mathf.RoundToInt(settings.ParticleCount * bigger), settings.ParticleSpeed, settings.ParticleSize, settings.ParticleSeconds * bigger);
            sounds.Play(isThreeStar ? SoundCue.MergeFanfare : SoundCue.MergeChime);

            if (isThreeStar)
            {
                shake.Shake(settings.ThreeStarShake);
                PanelMotion.Shake(shakeTarget, settings.ThreeStarUiShakeSeconds, settings.ThreeStarUiShakePixels);
            }
        }
    }
}
