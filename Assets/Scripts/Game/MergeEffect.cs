using System;
using System.Collections.Generic;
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

        [Header("Cascade")]
        [SerializeField, Min(0f), Tooltip("Real seconds to wait after a merge's burst before the next merge of the same purchase starts (a 3-star merge after a 2-star one), so each one can be seen.")]
        private float cascadePauseSeconds = 0.4f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the 2-star unit takes to pop into view between the two merges of a cascade, standing where the 3-star merge will pull it from.")]
        private float carriedPopSeconds = 0.2f;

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
        public float CascadePauseSeconds => cascadePauseSeconds;
        public float CarriedPopSeconds => carriedPopSeconds;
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
    /// When one purchase causes a cascade (a 2-star merge that completes a 3-star one) the merges play one after
    /// another: the 2-star pull and burst finish, the 2-star unit stands there a moment, and only then does the 3-star
    /// pull, burst and shake play.
    /// </summary>
    public sealed class MergeEffect
    {
        private readonly PanelEffects effects;
        private readonly SlotViews views;
        private readonly SoundPlayer sounds;
        private readonly ScreenShake shake;
        private readonly VisualElement shakeTarget;
        private readonly MergeFeedbackSettings settings;
        private readonly Queue<QueuedMerge> waiting = new Queue<QueuedMerge>();

        private bool isPlaying;
        private Slot lastTarget;

        public MergeEffect(PanelEffects effects, SlotViews views, SoundPlayer sounds, ScreenShake shake, VisualElement shakeTarget, MergeFeedbackSettings settings)
        {
            this.effects = effects;
            this.views = views;
            this.sounds = sounds;
            this.shake = shake;
            this.shakeTarget = shakeTarget;
            this.settings = settings;
        }

        /// <summary>
        /// Plays a merge, or queues it behind the merge still playing. Merges arrive lowest star level first, so a
        /// cascade plays in the right order.
        /// </summary>
        /// <param name="merge">What merged.</param>
        /// <param name="sprite">The unit's shape.</param>
        /// <param name="tint">The unit's colour.</param>
        /// <param name="boughtCardArea">Where the shop card the third copy came from is, or null when no copy was just bought.</param>
        public void Play(MergeInfo merge, Sprite sprite, Color tint, Rect? boughtCardArea)
        {
            views.SetHeld(merge.Target, true);
            var queued = new QueuedMerge(merge, sprite, tint, boughtCardArea);
            if (!isPlaying)
            {
                isPlaying = true;
                lastTarget = merge.Target;
                Begin(queued);
                return;
            }

            // The screen already shows the finished state, so the copies of this merge are gone from their slots:
            // stand a ghost in each until it is this merge's turn (the previous merge's unit gets its own when it lands).
            for (int i = 0; i < merge.Sources.Count; i++)
            {
                if (!merge.Sources[i].Equals(lastTarget))
                {
                    queued.SourceGhosts[i] = effects.Ghost(views.RectOf(merge.Sources[i]), sprite, tint);
                }
            }

            lastTarget = merge.Target;
            waiting.Enqueue(queued);
        }

        private void Begin(QueuedMerge queued)
        {
            MergeInfo merge = queued.Merge;
            Rect target = views.RectOf(merge.Target);
            for (int i = 0; i < merge.Sources.Count; i++)
            {
                Rect area = views.RectOf(merge.Sources[i]);
                VisualElement ghost = queued.SourceGhosts[i] ?? effects.Ghost(area, queued.Sprite, queued.Tint);
                PullToward(ghost, target.center - area.center);
            }

            if (queued.BoughtCardArea.HasValue && merge.IncludesBoughtCard)
            {
                Vector2 center = queued.BoughtCardArea.Value.center;
                var size = new Vector2(settings.CardCopySize, settings.CardCopySize);
                PullToward(effects.Ghost(new Rect(center - size * 0.5f, size), queued.Sprite, queued.Tint), target.center - center);
            }

            shakeTarget.schedule.Execute(() => Arrive(queued, target)).StartingIn((long)(settings.PullSeconds * 1000f));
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

        private void Arrive(QueuedMerge queued, Rect target)
        {
            MergeInfo merge = queued.Merge;
            bool isThreeStar = merge.StarLevel >= SimulationRules.MAX_STAR_LEVEL;
            float bigger = isThreeStar ? settings.ThreeStarMultiplier : 1f;

            int feedsNext = waiting.Count > 0 ? waiting.Peek().IndexOfSource(merge.Target) : -1;
            if (feedsNext >= 0)
            {
                ShowCarriedUnit(queued, target, waiting.Peek(), feedsNext);
            }
            else
            {
                views.SetHeld(merge.Target, false);
                views.Pop(merge.Target);
                views.PopStars(merge.Target, settings.PipStaggerSeconds, settings.PipPopSeconds, settings.PipOvershoot);
            }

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

            if (waiting.Count == 0)
            {
                isPlaying = false;
                return;
            }

            shakeTarget.schedule.Execute(() => Begin(waiting.Dequeue())).StartingIn((long)(settings.CascadePauseSeconds * 1000f));
        }

        /// <summary>
        /// The merged unit is about to be one of the copies of the next merge, so it is not shown as a finished unit.
        /// A ghost of it pops in where it landed, for the next merge to pull; the slot stays hidden if the next merge's
        /// unit ends up there.
        /// </summary>
        private void ShowCarriedUnit(QueuedMerge queued, Rect target, QueuedMerge next, int sourceIndex)
        {
            VisualElement carried = effects.Ghost(target, queued.Sprite, queued.Tint);
            PanelMotion.Pop(carried, settings.CarriedPopSeconds, settings.PipOvershoot);
            next.SourceGhosts[sourceIndex] = carried;
            if (!queued.Merge.Target.Equals(next.Merge.Target))
            {
                views.SetHeld(queued.Merge.Target, false);
            }
        }

        /// <summary>A merge waiting for its turn, with the ghosts already standing in for the copies that are gone from their slots.</summary>
        private sealed class QueuedMerge
        {
            public QueuedMerge(MergeInfo merge, Sprite sprite, Color tint, Rect? boughtCardArea)
            {
                Merge = merge;
                Sprite = sprite;
                Tint = tint;
                BoughtCardArea = boughtCardArea;
                SourceGhosts = new VisualElement[merge.Sources.Count];
            }

            public MergeInfo Merge { get; }
            public Sprite Sprite { get; }
            public Color Tint { get; }
            public Rect? BoughtCardArea { get; }

            /// <summary>One entry per source slot of the merge: the ghost standing in for it, or null when it has none yet.</summary>
            public VisualElement[] SourceGhosts { get; }

            /// <summary>The index of a slot among the merge's sources, or -1.</summary>
            public int IndexOfSource(Slot slot)
            {
                for (int i = 0; i < Merge.Sources.Count; i++)
                {
                    if (Merge.Sources[i].Equals(slot))
                    {
                        return i;
                    }
                }

                return -1;
            }
        }
    }
}
