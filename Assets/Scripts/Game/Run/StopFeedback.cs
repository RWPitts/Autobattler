using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The lengths, strengths and colours of the feedback of the stop panels: taking or buying a unit, an event's effects, a camp's rest, training and carving.</summary>
    [Serializable]
    public sealed class StopFeedbackSettings
    {
        [SerializeField, Min(0f), Tooltip("Real seconds the screen waits after an action that closes a panel, so its feedback can be seen before the map comes back.")]
        private float holdSeconds = 0.75f;

        [SerializeField, Min(0), Tooltip("Particles thrown out of what the player picked.")]
        private int burstCount = 16;

        [SerializeField, Min(0f), Tooltip("Pixels per second of the fastest particle.")]
        private float burstSpeed = 240f;

        [SerializeField, Min(1f), Tooltip("Pixels across of a particle.")]
        private float burstSize = 9f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a particle lasts.")]
        private float burstSeconds = 0.6f;

        [SerializeField, Tooltip("The particles of a gold payment or gain.")]
        private Color goldColor = new Color(0.949f, 0.702f, 0.239f, 1f);

        [SerializeField, Tooltip("The particles of XP.")]
        private Color xpColor = new Color(0.55f, 0.8f, 1f, 1f);

        [SerializeField, Tooltip("The particles of hearts gained.")]
        private Color heartColor = new Color(1f, 0.45f, 0.5f, 1f);

        [SerializeField, Tooltip("The particles of a unit taken or bought.")]
        private Color unitColor = new Color(0.5f, 1f, 0.6f, 1f);

        [SerializeField, Min(0.05f), Tooltip("Real seconds a unit takes to pop into your army.")]
        private float popSeconds = 0.4f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size a new unit swells before it settles.")]
        private float popOvershoot = 1.6f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a refused card or button wobbles.")]
        private float refusedShakeSeconds = 0.3f;

        [SerializeField, Min(0f), Tooltip("Pixels a refused card or button wobbles sideways.")]
        private float refusedShakePixels = 8f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds the floating text (\"+4 XP\") rises and fades.")]
        private float floatSeconds = 0.9f;

        [SerializeField, Min(0f), Tooltip("Pixels the floating text rises.")]
        private float floatPixels = 70f;

        [SerializeField, Tooltip("The chips of stone flying off a die face carved at a camp.")]
        private Color chipColor = new Color(0.6f, 0.53f, 0.45f, 1f);

        [SerializeField, Min(0f), Tooltip("Real seconds between the first and the second carved face popping.")]
        private float carveStaggerSeconds = 0.15f;

        public float HoldSeconds => holdSeconds;
        public int BurstCount => burstCount;
        public float BurstSpeed => burstSpeed;
        public float BurstSize => burstSize;
        public float BurstSeconds => burstSeconds;
        public Color GoldColor => goldColor;
        public Color XpColor => xpColor;
        public Color HeartColor => heartColor;
        public Color UnitColor => unitColor;
        public float PopSeconds => popSeconds;
        public float PopOvershoot => popOvershoot;
        public float RefusedShakeSeconds => refusedShakeSeconds;
        public float RefusedShakePixels => refusedShakePixels;
        public float FloatSeconds => floatSeconds;
        public float FloatPixels => floatPixels;
        public Color ChipColor => chipColor;
        public float CarveStaggerSeconds => carveStaggerSeconds;
    }

    /// <summary>
    /// What the stop panels play when the player acts: every action gets a sound, a motion and particles (the gold
    /// counter and the hearts in the top bar answer on their own when the numbers change). It only shows what the rules
    /// did and never changes the game.
    /// </summary>
    public sealed class StopFeedback
    {
        private const float RING_SECONDS = 0.5f;
        private const float RING_THICKNESS = 4f;

        private readonly PanelEffects effects;
        private readonly PanelFloatText floatText;
        private readonly SoundPlayer sounds;
        private readonly StopFeedbackSettings settings;

        public StopFeedback(PanelEffects effects, SoundPlayer sounds, StopFeedbackSettings settings)
        {
            this.effects = effects;
            this.sounds = sounds;
            this.settings = settings;
            floatText = new PanelFloatText(effects, settings.FloatSeconds, settings.FloatPixels);
        }

        public float HoldSeconds => settings.HoldSeconds;

        /// <summary>A unit was bought (merchant) or taken (reward): particles from its card, a sound, and the unit pops into the army.</summary>
        public void UnitTaken(Rect cardArea, bool isPaid, VisualElement armySlot)
        {
            sounds.Play(isPaid ? SoundCue.Coin : SoundCue.LevelUp);
            effects.Burst(cardArea.center, isPaid ? settings.GoldColor : settings.UnitColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
            if (armySlot == null)
            {
                return;
            }

            PanelMotion.Pop(armySlot, settings.PopSeconds, settings.PopOvershoot);
        }

        /// <summary>An event choice was taken: sounds and particles for what it did, from the button that was pressed.</summary>
        public void EventChosen(EventChoice choice, Rect buttonArea)
        {
            Vector2 center = buttonArea.center;
            if (choice.GoldChange > 0)
            {
                sounds.Play(SoundCue.Coin);
                effects.Burst(center, settings.GoldColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
            }
            else if (choice.GoldChange < 0)
            {
                sounds.Play(SoundCue.CoinSell);
            }

            if (choice.HeartsChange > 0)
            {
                HeartsGained(center);
            }
            else if (choice.HeartsChange < 0)
            {
                sounds.Play(SoundCue.HeartSpent);
            }

            foreach (EventEffect effect in choice.Effects)
            {
                if (effect.Kind == EventEffectKind.Xp)
                {
                    XpGained(center, effect.Amount);
                }
            }

            if (choice.UnitRank > 0)
            {
                sounds.Play(SoundCue.LevelUp);
                effects.Burst(center, settings.UnitColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
            }
        }

        /// <summary>A camp (or an event) restored hearts: a sound and hearts-coloured particles (the counter in the top bar swells on its own).</summary>
        public void HeartsGained(Vector2 center)
        {
            sounds.Play(SoundCue.HeartGained);
            effects.Burst(center, settings.HeartColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
        }

        /// <summary>Training at a camp (or an event) gave XP.</summary>
        public void XpGained(Vector2 center, int amount)
        {
            sounds.Play(SoundCue.XpGain);
            effects.Burst(center, settings.XpColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
            floatText.Show(center, GameText.Format("camp.xp_gained", amount), settings.XpColor);
        }

        /// <summary>Two die faces were carved into a class at a camp: each takes the class's band and pops, one after the other, with stone chips, a thud and the rank-up chime, and "+2 Rogue" rises.</summary>
        public void FacesCarved(VisualElement firstFace, VisualElement secondFace, UnitClass unitClass)
        {
            VisualElement[] carved = { firstFace, secondFace };
            for (int i = 0; i < carved.Length; i++)
            {
                ClassBand.Show(carved[i], unitClass);
                PanelMotion.Pop(carved[i], settings.PopSeconds, settings.PopOvershoot, i * settings.CarveStaggerSeconds);
                effects.Burst(carved[i].worldBound.center, settings.ChipColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
            }

            sounds.Play(SoundCue.Thud);
            sounds.Play(SoundCue.RankUp);
            Vector2 between = (firstFace.worldBound.center + secondFace.worldBound.center) * 0.5f;
            floatText.Show(between, GameText.Format("camp.carved", carved.Length, ClassText.NameOf(unitClass)), settings.ChipColor);
        }

        /// <summary>A refused action: the error buzz and a wobble of what was pressed (the screen shows the reason).</summary>
        public void Refused(VisualElement pressed)
        {
            sounds.Play(SoundCue.Error);
            if (pressed != null)
            {
                PanelMotion.Shake(pressed, settings.RefusedShakeSeconds, settings.RefusedShakePixels);
            }
        }
    }
}
