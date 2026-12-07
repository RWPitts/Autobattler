using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The lengths, strengths and colours of the feedback of the stop panels: taking or buying a unit, an event's effects, a camp's rest, training and carving, placing a special face, and the leader and boon picks.</summary>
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

        [SerializeField, Tooltip("The glow over a picked leader, boon or Captain unit card, and its particles.")]
        private Color pickColor = new Color(1f, 0.84f, 0.42f, 1f);

        [SerializeField, Min(0.05f), Tooltip("Real seconds the glow over a picked card takes to fade.")]
        private float pickGlowSeconds = 0.35f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a picked leader's portrait (or boon's icon, or Captain unit) takes to fly to its place in the top bar.")]
        private float pickFlySeconds = 0.55f;

        [SerializeField, Tooltip("Pixels the flight of a pick bows upward on its way to the top bar.")]
        private float pickFlyArcPixels = 90f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds each boon card takes to turn over after a reroll.")]
        private float rerollFlipSeconds = 0.25f;

        [SerializeField, Min(0f), Tooltip("Real seconds between one rerolled boon card turning over and the next.")]
        private float rerollStaggerSeconds = 0.08f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a placed die face takes to stamp onto its tile: it starts big and slams down to its size.")]
        private float stampSeconds = 0.3f;

        [SerializeField, Min(1f), Tooltip("How big the placed face starts before it slams down (1.5 is 50 percent bigger).")]
        private float stampScale = 1.5f;

        [SerializeField, Tooltip("The flash over a die face as a special face is stamped onto it.")]
        private Color stampFlashColor = new Color(1f, 0.84f, 0.35f, 0.8f);

        [SerializeField, Min(0.05f), Tooltip("Real seconds the flash over a stamped face takes to fade.")]
        private float stampFlashSeconds = 0.4f;

        [SerializeField, Min(0f), Tooltip("Real seconds a pressed face card (or the Gild button) pops before the face placer opens.")]
        private float placerOpenSeconds = 0.2f;

        [SerializeField, Min(1f), Tooltip("How much bigger that card or button swells as it pops.")]
        private float placerOpenScale = 1.08f;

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
        public Color PickColor => pickColor;
        public float PickGlowSeconds => pickGlowSeconds;
        public float PickFlySeconds => pickFlySeconds;
        public float PickFlyArcPixels => pickFlyArcPixels;
        public float RerollFlipSeconds => rerollFlipSeconds;
        public float RerollStaggerSeconds => rerollStaggerSeconds;
        public float StampSeconds => stampSeconds;
        public float StampScale => stampScale;
        public Color StampFlashColor => stampFlashColor;
        public float StampFlashSeconds => stampFlashSeconds;
        public float PlacerOpenSeconds => placerOpenSeconds;
        public float PlacerOpenScale => placerOpenScale;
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

        /// <summary>How long the screen waits after a face card or the Gild button is pressed, so its pop shows before the face placer opens.</summary>
        public float PlacerOpenSeconds => settings.PlacerOpenSeconds;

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

        /// <summary>Die faces were carved into a class (two at a camp, one on each die for the Banner-Bearer): each takes the class's band and pops, one after the other, with stone chips, a thud and the rank-up chime, and "+2 Rogue" rises.</summary>
        public void FacesCarved(IReadOnlyList<VisualElement> carved, UnitClass unitClass)
        {
            Vector2 between = Vector2.zero;
            for (int i = 0; i < carved.Count; i++)
            {
                ClassBand.Show(carved[i], unitClass);
                PanelMotion.Pop(carved[i], settings.PopSeconds, settings.PopOvershoot, i * settings.CarveStaggerSeconds);
                effects.Burst(carved[i].worldBound.center, settings.ChipColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
                between += carved[i].worldBound.center / carved.Count;
            }

            sounds.Play(SoundCue.Thud);
            sounds.Play(SoundCue.RankUp);
            floatText.Show(between, GameText.Format("camp.carved", carved.Count, ClassText.NameOf(unitClass)), settings.ChipColor);
        }

        /// <summary>The Banner-Bearer's carve: the faces pop as at a camp, then the leader's portrait in the top bar swells.</summary>
        public void BannerCarved(IReadOnlyList<VisualElement> carved, UnitClass unitClass, VisualElement leaderSlot)
        {
            FacesCarved(carved, unitClass);
            PanelMotion.Pulse(leaderSlot, settings.PopSeconds, settings.PopOvershoot, carved.Count * settings.CarveStaggerSeconds);
        }

        /// <summary>A face card or the Gild button was pressed: it swells with a click as the face placer opens.</summary>
        public void PlacerOpening(VisualElement pressed)
        {
            sounds.Play(SoundCue.MenuOpen);
            PanelMotion.Pulse(pressed, settings.PlacerOpenSeconds, settings.PlacerOpenScale);
        }

        /// <summary>
        /// A special face was placed on a die: it stamps onto its tile (starting big, slamming down) under a gold flash, a
        /// Gilded face with a burst of gold, with the coin sound when it was paid for and the pick fanfare otherwise.
        /// </summary>
        public void FacePlaced(VisualElement tile, FaceKind kind, bool isPaid)
        {
            Rect area = tile.worldBound;
            sounds.Play(isPaid ? SoundCue.Coin : SoundCue.LevelUp);
            PanelTween.Run(
                tile,
                settings.StampSeconds,
                progress => tile.style.scale = new Scale(Vector3.one * Mathf.Lerp(settings.StampScale, 1f, Easing.InQuad(progress))),
                () =>
                {
                    tile.style.scale = StyleKeyword.Null;
                    effects.Flash(area, settings.StampFlashColor, settings.StampFlashSeconds);
                    sounds.Play(SoundCue.Thud);
                    if (kind == FaceKind.Gilded)
                    {
                        effects.Burst(area.center, settings.GoldColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
                    }
                });
        }

        /// <summary>Gilded Path's count went down between its placements: the title swells as it shows the new count.</summary>
        public void CountedDown(VisualElement title)
        {
            PanelMotion.Pulse(title, settings.PopSeconds, settings.PlacerOpenScale);
        }

        /// <summary>
        /// A leader or a boon was picked: its card glows and swells with particles and the level-up fanfare, and a copy of its
        /// picture flies to its slot in the top bar, which pops in with a thud as it lands.
        /// </summary>
        public void PickTaken(VisualElement card, VisualElement picture, string artClass, VisualElement slot)
        {
            CardPicked(card);
            var copy = new VisualElement();
            copy.AddToClassList("pick-art");
            copy.AddToClassList(artClass);
            effects.Adopt(copy);
            FlyToSlot(copy, picture.worldBound, slot, () => effects.Discard(copy));
        }

        /// <summary>The Captain's unit was picked: its card glows and swells, and the unit's shape flies to the Captain's portrait in the top bar.</summary>
        public void CaptainUnitTaken(VisualElement card, VisualElement portrait, Sprite sprite, Color tint, VisualElement leaderSlot)
        {
            CardPicked(card);
            VisualElement ghost = effects.Ghost(portrait.worldBound, sprite, tint);
            FlyToSlot(ghost, portrait.worldBound, leaderSlot, () => effects.Release(ghost));
        }

        /// <summary>The boon pick's free reroll: a shuffle, a puff from the button, and the new cards turn over one after the other.</summary>
        public void BoonsRerolled(IReadOnlyList<VisualElement> cards, VisualElement button)
        {
            sounds.Play(SoundCue.Shuffle);
            effects.Burst(button.worldBound.center, settings.PickColor, settings.BurstCount / 2, settings.BurstSpeed * 0.6f, settings.BurstSize, settings.BurstSeconds);
            for (int i = 0; i < cards.Count; i++)
            {
                PanelMotion.Flip(cards[i], settings.RerollFlipSeconds, i * settings.RerollStaggerSeconds);
            }
        }

        private void CardPicked(VisualElement card)
        {
            Rect area = card.worldBound;
            sounds.Play(SoundCue.LevelUp);
            effects.Flash(area, new Color(settings.PickColor.r, settings.PickColor.g, settings.PickColor.b, 0.6f), settings.PickGlowSeconds);
            effects.Burst(area.center, settings.PickColor, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
            PanelMotion.Pulse(card, settings.PopSeconds, 1.08f);
        }

        /// <summary>
        /// Moves an element of the effects layer from <paramref name="from"/> onto <paramref name="slot"/> on a bowed path,
        /// shrinking to the slot's size; the slot stays hidden until it lands, then pops with a thud and particles.
        /// </summary>
        private void FlyToSlot(VisualElement copy, Rect from, VisualElement slot, Action done)
        {
            Rect to = slot.worldBound;
            slot.style.opacity = 0f;
            PanelTween.Run(
                copy,
                settings.PickFlySeconds,
                progress =>
                {
                    float eased = Easing.OutCubic(progress);
                    float lift = Mathf.Sin(progress * Mathf.PI) * settings.PickFlyArcPixels;
                    copy.style.left = Mathf.Lerp(from.x, to.x, eased);
                    copy.style.top = Mathf.Lerp(from.y, to.y, eased) - lift;
                    copy.style.width = Mathf.Lerp(from.width, to.width, eased);
                    copy.style.height = Mathf.Lerp(from.height, to.height, eased);
                },
                () =>
                {
                    done();
                    slot.style.opacity = StyleKeyword.Null;
                    PanelMotion.Pop(slot, settings.PopSeconds, settings.PopOvershoot);
                    effects.Burst(to.center, settings.PickColor, settings.BurstCount, settings.BurstSpeed * 0.7f, settings.BurstSize, settings.BurstSeconds);
                    sounds.Play(SoundCue.Thud);
                });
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
