using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How the Recruit dice answer a throw, a claim, a pass and a rethrow.</summary>
    [Serializable]
    public sealed class DiceFeedbackSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds one die takes to tumble in on a throw.")]
        private float tumbleSeconds = 0.22f;

        [SerializeField, Min(0f), Tooltip("Real seconds between one die starting its tumble and the next one starting.")]
        private float tumbleStaggerSeconds = 0.05f;

        [SerializeField, Min(1f), Tooltip("How far past its size a die swells as it lands (1.15 is 15 percent).")]
        private float tumbleOvershoot = 1.15f;

        [SerializeField, Tooltip("How far, in degrees, a die turns as it tumbles in.")]
        private float tumbleDegrees = 120f;

        [SerializeField, Min(0f), Tooltip("Real seconds after a throw before the tray takes a click, so a double click can't claim twice.")]
        private float inputDelaySeconds = 0.15f;

        [SerializeField, Tooltip("Colour of the dust that puffs out from under a die as it lands.")]
        private Color dustColor = new Color(0.96f, 0.92f, 0.82f, 0.8f);

        [SerializeField, Min(0), Tooltip("How many specks of dust puff out from under each die.")]
        private int dustCount = 5;

        [SerializeField, Min(0f), Tooltip("How fast the dust starts, in pixels per second.")]
        private float dustSpeed = 180f;

        [SerializeField, Min(2f), Tooltip("Size of a speck of dust in pixels.")]
        private float dustSize = 10f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a speck of dust lives.")]
        private float dustSeconds = 0.3f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a claimed unit takes to fly from its die to the bench.")]
        private float claimFlySeconds = 0.25f;

        [SerializeField, Tooltip("Colour of the flash over a die whose unit was claimed.")]
        private Color claimFlashColor = new Color(1f, 1f, 1f, 0.8f);

        [SerializeField, Min(0.01f), Tooltip("Real seconds the flash over a claimed die takes to fade.")]
        private float claimFlashSeconds = 0.18f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the units of passed (or not claimed) dice take to drop away and fade.")]
        private float dropSeconds = 0.22f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, those units drop.")]
        private float dropPixels = 50f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the old units take to spin away on a rethrow.")]
        private float spinSeconds = 0.18f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the pip of a used roll swells as it goes out.")]
        private float pipPulseSeconds = 0.25f;

        [SerializeField, Min(1f), Tooltip("How much bigger the pip of a used roll swells (1.6 is 60 percent).")]
        private float pipPulseScale = 1.6f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the rolls-left pips swell when the pointer is on Fight while rolls are left (unused rolls are lost).")]
        private float nudgeSeconds = 0.3f;

        [SerializeField, Min(1f), Tooltip("How much bigger the rolls-left pips swell for that nudge.")]
        private float nudgeScale = 1.2f;

        public float TumbleSeconds => tumbleSeconds;
        public float TumbleStaggerSeconds => tumbleStaggerSeconds;
        public float TumbleOvershoot => tumbleOvershoot;
        public float TumbleDegrees => tumbleDegrees;
        public float InputDelaySeconds => inputDelaySeconds;
        public Color DustColor => dustColor;
        public int DustCount => dustCount;
        public float DustSpeed => dustSpeed;
        public float DustSize => dustSize;
        public float DustSeconds => dustSeconds;
        public float ClaimFlySeconds => claimFlySeconds;
        public Color ClaimFlashColor => claimFlashColor;
        public float ClaimFlashSeconds => claimFlashSeconds;
        public float DropSeconds => dropSeconds;
        public float DropPixels => dropPixels;
        public float SpinSeconds => spinSeconds;
        public float PipPulseSeconds => pipPulseSeconds;
        public float PipPulseScale => pipPulseScale;
        public float NudgeSeconds => nudgeSeconds;
        public float NudgeScale => nudgeScale;
    }

    /// <summary>
    /// The juice of the Recruit dice. A throw: the dice tumble in with a shuffle and a puff of dust. A claim: the die
    /// flashes and its unit flies to the bench, landing with a thud. A pass: the units drop away with a soft click.
    /// A rethrow: the button pops with a coin sound and the old units spin away. A used roll's pip swells as it goes out.
    /// Copies of the units showing are taken just before each dice action, since the state throws again at once.
    /// </summary>
    public sealed class DiceFeedback : IDisposable
    {
        private readonly BattleFlow loop;
        private readonly PrepState state;
        private readonly PanelEffects effects;
        private readonly DiceTrayView tray;
        private readonly ShopView shop;
        private readonly SlotViews views;
        private readonly SoundPlayer sounds;
        private readonly DiceFeedbackSettings settings;
        private VisualElement[] outgoing;
        private Slot? joined;

        public DiceFeedback(BattleFlow loop, PanelEffects effects, DiceTrayView tray, ShopView shop, SlotViews views, SoundPlayer sounds, DiceFeedbackSettings settings)
        {
            this.loop = loop;
            state = loop.State;
            this.effects = effects;
            this.tray = tray;
            this.shop = shop;
            this.views = views;
            this.sounds = sounds;
            this.settings = settings;
            state.OnUnitJoined += HandleUnitJoined;
            state.OnFaceClaimed += HandleFaceClaimed;
            state.OnRollPassed += HandleRollPassed;
            state.OnDiceThrown += HandleDiceThrown;
        }

        public void Dispose()
        {
            state.OnUnitJoined -= HandleUnitJoined;
            state.OnFaceClaimed -= HandleFaceClaimed;
            state.OnRollPassed -= HandleRollPassed;
            state.OnDiceThrown -= HandleDiceThrown;
        }

        /// <summary>The prep screen has just appeared: the dice tumble in when they have a throw.</summary>
        public void PrepShown()
        {
            PlayThrow();
        }

        /// <summary>Call just before a claim, pass or rethrow: the units showing are copied so they can leave in style.</summary>
        public void ActionStarting()
        {
            DiscardOutgoing();
            outgoing = tray.CopyFaceIcons(effects);
        }

        /// <summary>The dice action was refused: the copies are not needed.</summary>
        public void ActionRefused()
        {
            DiscardOutgoing();
        }

        public void Rethrown()
        {
            sounds.Play(SoundCue.Coin);
            shop.PopButton(tray.RethrowButton);
        }

        private void HandleUnitJoined(Slot slot)
        {
            joined = slot;
        }

        private void HandleFaceClaimed(int die)
        {
            tray.PulsePip(state.Dice.RollsLeft);
            effects.Flash(tray.DieRect(die), settings.ClaimFlashColor, settings.ClaimFlashSeconds);
            VisualElement ghost = outgoing?[die];
            if (ghost != null && joined.HasValue)
            {
                outgoing[die] = null;
                FlyToBench(ghost, joined.Value);
            }

            ReleaseOutgoing(Drop);
        }

        private void HandleRollPassed()
        {
            sounds.Play(SoundCue.MenuOpen);
            tray.PulsePip(state.Dice.RollsLeft);
            ReleaseOutgoing(Drop);
        }

        private void HandleDiceThrown()
        {
            if (loop.Phase != BattlePhase.Prep)
            {
                return;
            }

            ReleaseHeldCopies();
            ReleaseOutgoing(Spin);
            PlayThrow();
        }

        private void PlayThrow()
        {
            if (state.Dice == null || state.Dice.RollsLeft == 0)
            {
                return;
            }

            tray.TumbleIn();
            sounds.Play(SoundCue.Shuffle);
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Rect area = tray.DieRect(die);
                effects.Burst(new Vector2(area.center.x, area.yMax), settings.DustColor, settings.DustCount, settings.DustSpeed, settings.DustSize, settings.DustSeconds);
            }
        }

        /// <summary>The claimed unit's copy flies from its die to its bench slot, which stays empty until it lands.</summary>
        private void FlyToBench(VisualElement ghost, Slot slot)
        {
            Rect from = new Rect(ghost.style.left.value.value, ghost.style.top.value.value, ghost.style.width.value.value, ghost.style.height.value.value);
            Rect slotRect = views.RectOf(slot);
            float size = Mathf.Min(slotRect.width, slotRect.height) * 0.7f;
            Rect to = new Rect(slotRect.center.x - size / 2f, slotRect.center.y - size / 2f, size, size);
            views.SetHeld(slot, true);
            PanelTween.Run(
                ghost,
                settings.ClaimFlySeconds,
                progress =>
                {
                    float eased = Easing.InQuad(progress);
                    ghost.style.left = Mathf.Lerp(from.x, to.x, eased);
                    ghost.style.top = Mathf.Lerp(from.y, to.y, eased);
                    ghost.style.width = Mathf.Lerp(from.width, to.width, eased);
                    ghost.style.height = Mathf.Lerp(from.height, to.height, eased);
                },
                () =>
                {
                    effects.Release(ghost);
                    views.SetHeld(slot, false);
                    views.Pop(slot);
                    sounds.Play(SoundCue.Thud);
                });
        }

        private void Drop(VisualElement copy)
        {
            PanelTween.Run(
                copy,
                settings.DropSeconds,
                progress =>
                {
                    copy.style.translate = new Translate(0f, settings.DropPixels * Easing.InQuad(progress));
                    copy.style.opacity = 1f - progress;
                },
                () => effects.Release(copy));
        }

        private void Spin(VisualElement copy)
        {
            PanelTween.Run(
                copy,
                settings.SpinSeconds,
                progress =>
                {
                    copy.style.rotate = new Rotate(new Angle(180f * progress, AngleUnit.Degree));
                    copy.style.scale = new Scale(Vector3.one * (1f - progress));
                    copy.style.opacity = 1f - progress;
                },
                () =>
                {
                    copy.style.rotate = StyleKeyword.Null;
                    effects.Release(copy);
                });
        }

        /// <summary>Sends every copy still waiting off with <paramref name="leave"/>.</summary>
        private void ReleaseOutgoing(Action<VisualElement> leave)
        {
            if (outgoing == null)
            {
                return;
            }

            foreach (VisualElement copy in outgoing)
            {
                if (copy != null)
                {
                    leave(copy);
                }
            }

            outgoing = null;
        }

        /// <summary>A die still held after the throw kept its unit, so its copy goes without leaving.</summary>
        private void ReleaseHeldCopies()
        {
            if (outgoing == null)
            {
                return;
            }

            for (int die = 0; die < outgoing.Length; die++)
            {
                if (outgoing[die] != null && state.Dice.IsLocked(die))
                {
                    effects.Release(outgoing[die]);
                    outgoing[die] = null;
                }
            }
        }

        private void DiscardOutgoing()
        {
            ReleaseOutgoing(effects.Release);
        }
    }
}
