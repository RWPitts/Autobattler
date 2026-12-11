using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// A Recruit throw played as a show. One rolling sound plays as the free dice are thrown into the tray one by one:
    /// each puffs a little dust at every wall it hits, and puffs dust as it lands; when the last one could still make a pair or a
    /// triple it flies longer; a Wild die's star flashes as it lands; the box gives a small shake as the last die lands.
    /// Once all have landed the combo is revealed: the matching dice glow and swell under a gold bracket with a "Pair!"
    /// or "Triple!" callout and a chime. A triple's dice first show their units as thrown, then flip edge-on, turn into
    /// the units one tier higher in a burst, hold for a hit-stop while the box shakes, and flip back with a pop. A press
    /// anywhere on prep lands every die at once.
    /// </summary>
    public sealed class DiceThrowShow
    {
        private const string LINK_CLASS = "dice-link";
        private const string LINK_PART_CLASS = "dice-link__part";
        private const string PAIR_CALLOUT_CLASS = "dice-callout";
        private const string TRIPLE_CALLOUT_CLASS = "dice-callout--triple";

        private readonly PrepState state;
        private readonly DiceTrayView tray;
        private readonly PanelEffects effects;
        private readonly SoundPlayer sounds;
        private readonly DiceFeedbackSettings settings;
        private readonly FaceClaimEffects faces;
        private readonly List<IVisualElementScheduledItem> steps = new List<IVisualElementScheduledItem>();
        private int diceToLand;
        private bool isRevealing;

        public DiceThrowShow(PrepState state, DiceTrayView tray, PanelEffects effects, SoundPlayer sounds, DiceFeedbackSettings settings, FaceClaimEffects faces)
        {
            this.state = state;
            this.tray = tray;
            this.effects = effects;
            this.sounds = sounds;
            this.settings = settings;
            this.faces = faces;
            tray.OnSettleRequested += Settle;
        }

        /// <summary>Whether a throw is being shown; the tray takes no clicks until it is over.</summary>
        public bool IsPlaying { get; private set; }

        /// <summary>Shows the current throw from the start, cutting short any show still running.</summary>
        public void Play()
        {
            StopSteps();
            IsPlaying = true;
            isRevealing = false;
            tray.BeginShow();

            DiceTray dice = state.Dice;
            var free = new List<int>();
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                if (dice.Shows(die) && !dice.IsLocked(die))
                {
                    free.Add(die);
                }
            }

            diceToLand = free.Count;
            if (diceToLand == 0)
            {
                Reveal();
                return;
            }

            sounds.Play(SoundCue.DiceRoll);
            for (int i = 0; i < free.Count; i++)
            {
                int die = free[i];
                bool isTeaser = i == free.Count - 1 && dice.CanComplete(die);
                float seconds = settings.ThrowSeconds + (isTeaser ? settings.TeaserSeconds : 0f);
                float spin = settings.ThrowSpinDegrees + (isTeaser ? settings.TeaserDegrees : 0f);
                tray.Throw(die, i * settings.TumbleStaggerSeconds, seconds, spin, Bounced, () => Landed(die));
            }
        }

        /// <summary>Lands every die still in the air at once; the reveal follows straight away.</summary>
        public void Settle()
        {
            if (IsPlaying && !isRevealing)
            {
                tray.LandAll();
            }
        }

        /// <summary>A thrown die hit a wall: a little dust where it hit.</summary>
        private void Bounced(Vector2 point)
        {
            effects.Burst(point, settings.DustColor, settings.BounceDustCount, settings.DustSpeed, settings.DustSize, settings.DustSeconds);
        }

        private void Landed(int die)
        {
            Rect area = tray.DieRect(die);
            effects.Burst(new Vector2(area.center.x, area.yMax), settings.DustColor, settings.DustCount, settings.DustSpeed, settings.DustSize, settings.DustSeconds);
            if (state.Dice.CardAt(die) != null && state.Dice.ThrownFace(die).Kind == FaceKind.Wild)
            {
                faces.WildLanded(tray.BadgeElement(die));
            }

            diceToLand--;
            if (diceToLand == 0)
            {
                PanelMotion.Shake(tray.BoxElement, settings.LandShakeSeconds, settings.LandShakePixels);
                Reveal();
            }
        }

        private void Reveal()
        {
            isRevealing = true;
            tray.ShowCombos();
            DiceTray dice = state.Dice;
            var matching = new List<int>();
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                if (dice.ComboAt(die) != DiceCombo.None)
                {
                    matching.Add(die);
                }
            }

            if (matching.Count == 0)
            {
                Finish();
                return;
            }

            bool isTriple = dice.IsTriple;
            sounds.Play(isTriple ? SoundCue.TripleJingle : SoundCue.PairChime);
            foreach (int die in matching)
            {
                effects.Flash(tray.DieRect(die), settings.ComboGlowColor, settings.ComboGlowSeconds);
                if (!isTriple)
                {
                    PanelMotion.Pulse(tray.DieElement(die), settings.ComboGlowSeconds, settings.ComboPulseScale);
                }
            }

            Rect span = Link(matching);
            string callout = GameText.Get(isTriple ? "dice.callout.triple" : "dice.callout.pair");
            effects.Callout(new Vector2(span.center.x, span.yMin), callout, isTriple ? TRIPLE_CALLOUT_CLASS : PAIR_CALLOUT_CLASS, settings.CalloutSeconds, settings.CalloutOvershoot, settings.CalloutRisePixels);

            if (isTriple)
            {
                FlipToRaised();
            }
            else
            {
                Finish();
            }
        }

        /// <summary>A gold bracket over the dice of a combo: a bar above the highest of them from the leftmost centre to the rightmost, with a leg down to the top of each die; it stays a moment, then fades. Returns where the bar is.</summary>
        private Rect Link(List<int> linked)
        {
            float left = float.MaxValue, right = float.MinValue, highest = float.MaxValue, lowest = float.MinValue;
            foreach (int die in linked)
            {
                Rect area = tray.DieRect(die);
                left = Mathf.Min(left, area.center.x);
                right = Mathf.Max(right, area.center.x);
                highest = Mathf.Min(highest, area.yMin);
                lowest = Mathf.Max(lowest, area.yMin);
            }

            float thickness = settings.LinkThickness;
            float top = highest - settings.LinkRisePixels;
            var span = new Rect(left, top, right - left, settings.LinkRisePixels);

            var link = new VisualElement();
            link.AddToClassList(LINK_CLASS);
            effects.Adopt(link);
            link.style.left = span.x - thickness * 0.5f;
            link.style.top = span.y;
            link.style.width = span.width + thickness;
            link.style.height = lowest - top;
            link.Add(LinkPart(0f, 0f, span.width + thickness, thickness));
            foreach (int die in linked)
            {
                Rect area = tray.DieRect(die);
                link.Add(LinkPart(area.center.x - left, 0f, thickness, area.yMin - top));
            }

            PanelTween.Run(
                link,
                settings.ComboGlowSeconds,
                progress => link.style.opacity = 1f - progress,
                () => effects.Discard(link),
                settings.LinkSeconds);
            return span;
        }

        /// <summary>One gold stroke of the combo bracket, placed in the bracket's own box.</summary>
        private static VisualElement LinkPart(float x, float y, float width, float height)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.AddToClassList(LINK_PART_CLASS);
            part.style.left = x;
            part.style.top = y;
            part.style.width = width;
            part.style.height = height;
            return part;
        }

        /// <summary>The triple's dice turn edge-on, show the raised units in a burst, hold, and turn back with a pop while the box shakes.</summary>
        private void FlipToRaised()
        {
            VisualElement box = tray.BoxElement;
            Run(settings.TripleFlipHalfSeconds, progress => ScaleDice(new Vector3(1f - progress, 1f, 1f)), () =>
            {
                for (int die = 0; die < RunRules.DICE_COUNT; die++)
                {
                    tray.ShowRaised(die);
                    Rect area = tray.DieRect(die);
                    effects.Burst(area.center, settings.TripleBurstColor, settings.TripleBurstCount, settings.DustSpeed, settings.DustSize, settings.DustSeconds);
                }

                Run(settings.HitStopSeconds, progress => { }, () =>
                {
                    PanelMotion.Shake(box, settings.TripleShakeSeconds, settings.TripleShakePixels);
                    Run(settings.TripleFlipHalfSeconds, progress =>
                    {
                        float swell = (settings.ComboPulseScale - 1f) * Mathf.Sin(progress * Mathf.PI);
                        ScaleDice(new Vector3(Easing.Pop(progress, settings.ComboPulseScale), 1f + swell, 1f));
                    }, () =>
                    {
                        for (int die = 0; die < RunRules.DICE_COUNT; die++)
                        {
                            tray.DieElement(die).style.scale = StyleKeyword.Null;
                        }

                        Finish();
                    });
                });
            });
        }

        private void ScaleDice(Vector3 scale)
        {
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                tray.DieElement(die).style.scale = new Scale(scale);
            }
        }

        /// <summary>One step of the reveal, kept so a new throw can cut the show short.</summary>
        private void Run(float seconds, Action<float> apply, Action onDone)
        {
            steps.Add(PanelTween.Run(tray.TrayElement, seconds, apply, onDone));
        }

        private void Finish()
        {
            steps.Clear();
            IsPlaying = false;
            isRevealing = false;
            tray.EndShow();
        }

        private void StopSteps()
        {
            foreach (IVisualElementScheduledItem step in steps)
            {
                step.Pause();
            }

            steps.Clear();
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                tray.DieElement(die).style.scale = StyleKeyword.Null;
            }
        }
    }
}
