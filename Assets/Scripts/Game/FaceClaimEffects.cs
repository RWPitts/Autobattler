using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// What the special faces of the Recruit dice play. A claimed Gold face's coin pile (or Gear face's crate) swells off
    /// its die and fades. Gold paid by a claim bursts from the die, its coins fly to the gold counter (which flashes as
    /// each lands) and "+3g" rises. A Gear face's piece flies to its new Armory chip with a thud. An Echo face sends a ring
    /// out from its die. A Wild die's star flashes with sparks as it lands and takes its class.
    /// </summary>
    public sealed class FaceClaimEffects
    {
        private const string ART_CLASS = "face-art";
        private const float ECHO_FLASH_SHARE = 0.5f;
        private const float ECHO_RING_START = 0.8f;
        private const float WILD_RING_GROWTH = 2f;
        private const float WILD_RING_THICKNESS = 3f;

        private readonly PanelEffects effects;
        private readonly GoldCounter gold;
        private readonly GearFeedback gear;
        private readonly SoundPlayer sounds;
        private readonly DiceFeedbackSettings settings;
        private readonly PanelFloatText floatText;

        public FaceClaimEffects(PanelEffects effects, GoldCounter gold, GearFeedback gear, SoundPlayer sounds, DiceFeedbackSettings settings)
        {
            this.effects = effects;
            this.gold = gold;
            this.gear = gear;
            this.sounds = sounds;
            this.settings = settings;
            floatText = new PanelFloatText(effects, settings.GoldFloatSeconds, settings.GoldFloatPixels);
        }

        /// <summary>A copy of a Gold face's coin pile or a Gear face's crate, laid over the die's picture, swells and fades.</summary>
        public void ArtPopped(FaceKind kind, Rect picture)
        {
            var art = new VisualElement();
            art.AddToClassList(ART_CLASS);
            FaceLook.ShowArt(art, kind);
            effects.Adopt(art);
            art.style.left = picture.x;
            art.style.top = picture.y;
            art.style.width = picture.width;
            art.style.height = picture.height;
            PanelTween.Run(
                art,
                settings.FacePopSeconds,
                progress =>
                {
                    art.style.scale = new Scale(Vector3.one * Mathf.Lerp(1f, settings.FacePopScale, Easing.OutCubic(progress)));
                    art.style.opacity = 1f - Easing.InQuad(progress);
                },
                () => effects.Discard(art));
        }

        /// <summary>A claim paid gold: a coin sound, sparks from the die, coins flying to the gold counter and the amount rising over the die.</summary>
        public void GoldGained(Rect die, int amount)
        {
            sounds.Play(SoundCue.Coin);
            Vector2 from = die.center;
            effects.Burst(from, settings.GoldColor, settings.GoldBurstCount, settings.DustSpeed, settings.DustSize, settings.DustSeconds);
            floatText.Show(new Vector2(from.x, die.yMin), GameText.Format("dice.face.gold.amount", amount), settings.GoldColor);
            Vector2 to = gold.Center;
            for (int i = 0; i < settings.GoldCoinCount; i++)
            {
                effects.Fly(from, to, settings.GoldColor, settings.GoldCoinSize, settings.GoldCoinFlySeconds, i * settings.GoldCoinStaggerSeconds, settings.GoldCoinArcPixels, gold.FlashGain);
            }
        }

        /// <summary>A Gear face gave a piece: it flies from the die to its new Armory chip, which pops, with a thud.</summary>
        public void GearGained(Rect die, OwnedGear piece)
        {
            gear.FlyToArmory(piece, die.center, SoundCue.Thud);
        }

        /// <summary>An Echo face was claimed: a ring spreads from its die, which flashes in the ring's colour.</summary>
        public void EchoClaimed(Rect die)
        {
            Color color = settings.EchoRingColor;
            effects.Flash(die, new Color(color.r, color.g, color.b, color.a * ECHO_FLASH_SHARE), settings.EchoRingSeconds);
            effects.Ring(die.center, die.width * ECHO_RING_START, die.width * settings.EchoRingScale, color, settings.EchoRingSeconds, settings.EchoRingThickness);
        }

        /// <summary>A Wild die landed and took its class: its star swells with sparks and a small ring.</summary>
        public void WildLanded(VisualElement badge)
        {
            Rect area = badge.worldBound;
            PanelMotion.Pulse(badge, settings.WildPopSeconds, settings.WildPopScale);
            effects.Burst(area.center, settings.WildFlashColor, settings.WildSparkCount, settings.DustSpeed, settings.DustSize, settings.DustSeconds);
            effects.Ring(area.center, area.width, area.width * WILD_RING_GROWTH, settings.WildFlashColor, settings.WildPopSeconds, WILD_RING_THICKNESS);
        }
    }
}
