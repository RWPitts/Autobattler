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

        [SerializeField, Min(0.05f), Tooltip("Real seconds the two picked pieces take to slide together at the blacksmith's Combine.")]
        private float forgeSlideSeconds = 0.3f;

        [SerializeField, Tooltip("The sparks where two pieces are combined, and the new piece's name rising.")]
        private Color sparkColor = new Color(1f, 0.72f, 0.3f, 1f);

        [SerializeField, Min(0.05f), Tooltip("Real seconds the two sacrificed pieces take to shrink and fade.")]
        private float sacrificeFadeSeconds = 0.3f;

        [SerializeField, Min(0), Tooltip("Particles thrown out of each sacrificed piece (Combine uses Burst Count).")]
        private int sacrificeBurstCount = 7;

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
        public float ForgeSlideSeconds => forgeSlideSeconds;
        public Color SparkColor => sparkColor;
        public float SacrificeFadeSeconds => sacrificeFadeSeconds;
        public int SacrificeBurstCount => sacrificeBurstCount;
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

        /// <summary>A piece of gear was bought (merchant) or taken (reward): particles from its card and a sound.</summary>
        public void OfferTaken(Rect cardArea, bool isPaid)
        {
            sounds.Play(isPaid ? SoundCue.Coin : SoundCue.LevelUp);
            effects.Burst(cardArea.center, isPaid ? settings.GoldColor : settings.UnitColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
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

            if (choice.UnitRank > 0 || choice.GearCount > 0)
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

        /// <summary>
        /// Two pieces were combined at the blacksmith: copies of the two picks slide together from where they were, and
        /// where they meet sparks fly with an anvil clang, the new piece pops in and its name rises.
        /// </summary>
        public void GearCombined(VisualElement firstCopy, Rect firstArea, VisualElement secondCopy, Rect secondArea, VisualElement made, string madeName)
        {
            Vector2 meet = (firstArea.center + secondArea.center) * 0.5f;
            Slide(firstCopy, firstArea, meet, () =>
            {
                sounds.Play(SoundCue.Anvil);
                effects.Burst(meet, settings.SparkColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
                floatText.Show(meet, madeName, settings.SparkColor);
            });
            Slide(secondCopy, secondArea, meet, null);
            if (made != null)
            {
                PanelMotion.Pop(made, settings.PopSeconds, settings.PopOvershoot, settings.ForgeSlideSeconds);
            }
        }

        /// <summary>Two pieces were sacrificed at the blacksmith: copies of the two picks shrink and fade where they were with a few sparks and a thud, and the new piece pops in.</summary>
        public void GearSacrificed(VisualElement firstCopy, Rect firstArea, VisualElement secondCopy, Rect secondArea, VisualElement made, string madeName)
        {
            sounds.Play(SoundCue.Thud);
            Fade(firstCopy, firstArea);
            Fade(secondCopy, secondArea);
            if (made != null)
            {
                PanelMotion.Pop(made, settings.PopSeconds, settings.PopOvershoot, settings.SacrificeFadeSeconds * 0.5f);
            }
        }

        /// <summary>A copy slides from its place to <paramref name="meet"/>, fading a little, then goes; <paramref name="onMeet"/> is called as it arrives.</summary>
        private void Slide(VisualElement copy, Rect area, Vector2 meet, Action onMeet)
        {
            Place(copy, area);
            Vector2 travel = meet - area.center;
            PanelTween.Run(
                copy,
                settings.ForgeSlideSeconds,
                progress =>
                {
                    float eased = Easing.InQuad(progress);
                    copy.style.translate = new Translate(travel.x * eased, travel.y * eased);
                    copy.style.opacity = 1f - 0.5f * eased;
                },
                () =>
                {
                    effects.Discard(copy);
                    onMeet?.Invoke();
                });
        }

        private void Fade(VisualElement copy, Rect area)
        {
            Place(copy, area);
            effects.Burst(area.center, settings.ChipColor, settings.SacrificeBurstCount, settings.BurstSpeed * 0.6f, settings.BurstSize, settings.BurstSeconds);
            PanelTween.Run(
                copy,
                settings.SacrificeFadeSeconds,
                progress =>
                {
                    copy.style.scale = new Scale(Vector3.one * (1f - 0.6f * progress));
                    copy.style.opacity = 1f - progress;
                },
                () => effects.Discard(copy));
        }

        /// <summary>Lays a copy of a piece over the place it was on the panel, in the effects layer.</summary>
        private void Place(VisualElement copy, Rect area)
        {
            effects.Adopt(copy);
            copy.style.left = area.x;
            copy.style.top = area.y;
            copy.style.width = area.width;
            copy.style.height = area.height;
            copy.style.marginLeft = copy.style.marginRight = copy.style.marginTop = copy.style.marginBottom = 0f;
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
