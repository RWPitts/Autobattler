using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How the Recruit dice answer a throw, a claim, a pass and a rethrow.</summary>
    [Serializable]
    public sealed class DiceFeedbackSettings
    {
        [SerializeField, Min(0.05f), Tooltip("Real seconds one die flies on a throw: from the tray's top-right edge, off the walls, to its rest spot.")]
        private float throwSeconds = 0.55f;

        [SerializeField, Min(0), Tooltip("Fewest walls a thrown die bounces off before it settles.")]
        private int minBounces = 1;

        [SerializeField, Min(0), Tooltip("Most walls a thrown die bounces off before it settles.")]
        private int maxBounces = 3;

        [SerializeField, Tooltip("How far, in degrees, a thrown die spins in flight (a fifth more or less, either way); it slows to upright as it settles.")]
        private float throwSpinDegrees = 720f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, along the felt's top edge the dice may enter left of its top-right corner, so they don't all fly in from one spot.")]
        private float throwStartSpreadPixels = 140f;

        [SerializeField, Min(0f), Tooltip("How much bigger a die is drawn at the top of its throw (0.35 is 35 percent); it shrinks to its size as it comes down.")]
        private float throwHeightScale = 0.35f;

        [SerializeField, Tooltip("How far, in pixels, a die's shadow lies from it at the top of its throw; it slides back under the die as it comes down.")]
        private Vector2 shadowHeightOffset = new Vector2(26f, 44f);

        [SerializeField, Min(0f), Tooltip("The size of a die's shadow at the top of its throw (0.6 is 60 percent).")]
        private float shadowHeightScale = 0.6f;

        [SerializeField, Range(0f, 1f), Tooltip("How see-through a die's shadow is at the top of its throw (0.35 is 35 percent of its full darkness).")]
        private float shadowHeightOpacity = 0.35f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds each face shows as a die's faces flicker by in flight; it shows its thrown face after its last bounce.")]
        private float faceCycleSeconds = 0.06f;

        [SerializeField, Min(0f), Tooltip("Real seconds a die swells as it settles on its spot, at the end of its flight.")]
        private float landPopSeconds = 0.12f;

        [SerializeField, Min(0f), Tooltip("Real seconds between one die landing and the next one landing (they land one by one, in order).")]
        private float tumbleStaggerSeconds = 0.15f;

        [SerializeField, Min(0f), Tooltip("Extra real seconds the last die flies when it could still make a pair or a triple: the suspense.")]
        private float teaserSeconds = 0.35f;

        [SerializeField, Tooltip("How much further, in degrees, that last die spins while it keeps the player waiting.")]
        private float teaserDegrees = 300f;

        [SerializeField, Min(1f), Tooltip("How far past its size a die swells as it lands (1.15 is 15 percent).")]
        private float tumbleOvershoot = 1.15f;

        [SerializeField, Min(0f), Tooltip("Real seconds after a throw before the tray takes a click, so a double click can't claim twice.")]
        private float inputDelaySeconds = 0.15f;

        [SerializeField, Tooltip("Hand-placed spots where the dice come to rest on the tray's felt; each throw picks one at random (a throw with held dice keeps the current one, so they stay put).")]
        private DiceRestPattern[] restPatterns = DiceRestPattern.Defaults();

        [SerializeField, Min(0f), Tooltip("How far, in pixels, a die may land from its spot, at random each throw (keep the spots this much further apart).")]
        private float restOffsetPixels = 10f;

        [SerializeField, Min(0f), Tooltip("How far, in degrees, a resting die may be turned either way, at random each throw.")]
        private float restTiltDegrees = 8f;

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

        [SerializeField, Min(0), Tooltip("How many specks of dust puff out where a thrown die hits a wall.")]
        private int bounceDustCount = 2;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the dice box shakes as the last die of a throw lands.")]
        private float landShakeSeconds = 0.12f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, the dice box shakes as the last die of a throw lands.")]
        private float landShakePixels = 3f;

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

        [SerializeField, Tooltip("Colour of the glow over the dice of a pair or a triple once they have landed.")]
        private Color comboGlowColor = new Color(1f, 0.84f, 0.35f, 0.55f);

        [SerializeField, Min(0.01f), Tooltip("Real seconds that glow takes to fade, and the dice of the combo take to swell and settle.")]
        private float comboGlowSeconds = 0.35f;

        [SerializeField, Min(1f), Tooltip("How much bigger the dice of a combo swell (1.12 is 12 percent); a triple's dice flip back with this pop.")]
        private float comboPulseScale = 1.12f;

        [SerializeField, Min(1f), Tooltip("Thickness in pixels of the gold bracket that joins the dice of a combo.")]
        private float linkThickness = 4f;

        [SerializeField, Min(0f), Tooltip("How far above the dice, in pixels, the bracket runs.")]
        private float linkRisePixels = 14f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the bracket stays before it fades.")]
        private float linkSeconds = 0.6f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds the 'Pair!' or 'Triple!' callout lives: it pops, rises and fades.")]
        private float calloutSeconds = 0.8f;

        [SerializeField, Min(1f), Tooltip("How far past its size the callout pops in (1.3 is 30 percent).")]
        private float calloutOvershoot = 1.3f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, the callout rises while it fades.")]
        private float calloutRisePixels = 30f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a triple's die takes to turn edge-on (and again to turn back) as it shows the unit one tier higher.")]
        private float tripleFlipHalfSeconds = 0.12f;

        [SerializeField, Tooltip("Colour of the burst from each die of a triple as it turns to the higher tier.")]
        private Color tripleBurstColor = new Color(1f, 0.84f, 0.35f, 1f);

        [SerializeField, Min(0), Tooltip("How many sparks burst from each die of a triple.")]
        private int tripleBurstCount = 12;

        [SerializeField, Min(0f), Tooltip("Real seconds the triple's dice hold edge-on before turning back: the hit-stop.")]
        private float hitStopSeconds = 0.08f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the dice tray shakes on a triple.")]
        private float tripleShakeSeconds = 0.25f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, the dice tray shakes on a triple.")]
        private float tripleShakePixels = 6f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a Hold tag pops when it is pressed.")]
        private float lockPopSeconds = 0.15f;

        [SerializeField, Min(1f), Tooltip("How far past its size the Hold tag pops (1.2 is 20 percent).")]
        private float lockPopOvershoot = 1.2f;

        [SerializeField, Tooltip("Colour of the coins, sparks and \"+3g\" of gold paid by a claim (a Gold face, or a pair with Lucky Pairs).")]
        private Color goldColor = new Color(0.949f, 0.702f, 0.239f, 1f);

        [SerializeField, Min(0), Tooltip("How many gold sparks burst from a die whose claim paid gold.")]
        private int goldBurstCount = 10;

        [SerializeField, Min(0), Tooltip("How many coins fly from that die to the gold counter.")]
        private int goldCoinCount = 5;

        [SerializeField, Min(2f), Tooltip("Pixels across of a flying coin.")]
        private float goldCoinSize = 14f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a coin takes to fly from the die to the gold counter.")]
        private float goldCoinFlySeconds = 0.45f;

        [SerializeField, Min(0f), Tooltip("Real seconds between one coin setting off and the next.")]
        private float goldCoinStaggerSeconds = 0.05f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, a coin's flight bows sideways at its middle.")]
        private float goldCoinArcPixels = 60f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds the \"+3g\" over a claimed die rises and fades.")]
        private float goldFloatSeconds = 0.9f;

        [SerializeField, Min(0f), Tooltip("Pixels the \"+3g\" rises.")]
        private float goldFloatPixels = 70f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a claimed Gold face's coin pile (or Gear face's crate) takes to swell off its die and fade.")]
        private float facePopSeconds = 0.3f;

        [SerializeField, Min(1f), Tooltip("How big that coin pile or crate swells as it fades (1.6 is 60 percent bigger).")]
        private float facePopScale = 1.6f;

        [SerializeField, Tooltip("Colour of the ring an Echo face sends out from its die as it is claimed, and of the die's flash.")]
        private Color echoRingColor = new Color(0.62f, 0.85f, 1f, 0.95f);

        [SerializeField, Min(0.05f), Tooltip("Real seconds the Echo ring takes to spread and fade.")]
        private float echoRingSeconds = 0.45f;

        [SerializeField, Min(1f), Tooltip("How wide the Echo ring spreads, in die widths.")]
        private float echoRingScale = 1.8f;

        [SerializeField, Min(1f), Tooltip("Thickness in pixels of the Echo ring.")]
        private float echoRingThickness = 5f;

        [SerializeField, Tooltip("Colour of the sparks and ring as a Wild die's star flashes on landing.")]
        private Color wildFlashColor = new Color(1f, 0.9f, 0.4f, 1f);

        [SerializeField, Min(0.05f), Tooltip("Real seconds the Wild star swells and settles as its die lands.")]
        private float wildPopSeconds = 0.35f;

        [SerializeField, Min(1f), Tooltip("How much bigger the Wild star swells (1.7 is 70 percent).")]
        private float wildPopScale = 1.7f;

        [SerializeField, Min(0), Tooltip("How many sparks fly from the Wild star as it flashes.")]
        private int wildSparkCount = 8;

        public float ThrowSeconds => throwSeconds;
        public int MinBounces => minBounces;
        public int MaxBounces => Mathf.Max(minBounces, maxBounces);
        public float ThrowSpinDegrees => throwSpinDegrees;
        public float ThrowStartSpreadPixels => throwStartSpreadPixels;
        public float ThrowHeightScale => throwHeightScale;
        public Vector2 ShadowHeightOffset => shadowHeightOffset;
        public float ShadowHeightScale => shadowHeightScale;
        public float ShadowHeightOpacity => shadowHeightOpacity;
        public float FaceCycleSeconds => faceCycleSeconds;
        public float LandPopSeconds => landPopSeconds;
        public float TumbleStaggerSeconds => tumbleStaggerSeconds;
        public float TumbleOvershoot => tumbleOvershoot;
        public float InputDelaySeconds => inputDelaySeconds;
        public DiceRestPattern[] RestPatterns => restPatterns;
        public float RestOffsetPixels => restOffsetPixels;
        public float RestTiltDegrees => restTiltDegrees;
        public Color DustColor => dustColor;
        public int DustCount => dustCount;
        public float DustSpeed => dustSpeed;
        public float DustSize => dustSize;
        public float DustSeconds => dustSeconds;
        public int BounceDustCount => bounceDustCount;
        public float LandShakeSeconds => landShakeSeconds;
        public float LandShakePixels => landShakePixels;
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
        public float TeaserSeconds => teaserSeconds;
        public float TeaserDegrees => teaserDegrees;
        public Color ComboGlowColor => comboGlowColor;
        public float ComboGlowSeconds => comboGlowSeconds;
        public float ComboPulseScale => comboPulseScale;
        public float LinkThickness => linkThickness;
        public float LinkRisePixels => linkRisePixels;
        public float LinkSeconds => linkSeconds;
        public float CalloutSeconds => calloutSeconds;
        public float CalloutOvershoot => calloutOvershoot;
        public float CalloutRisePixels => calloutRisePixels;
        public float TripleFlipHalfSeconds => tripleFlipHalfSeconds;
        public Color TripleBurstColor => tripleBurstColor;
        public int TripleBurstCount => tripleBurstCount;
        public float HitStopSeconds => hitStopSeconds;
        public float TripleShakeSeconds => tripleShakeSeconds;
        public float TripleShakePixels => tripleShakePixels;
        public float LockPopSeconds => lockPopSeconds;
        public float LockPopOvershoot => lockPopOvershoot;
        public Color GoldColor => goldColor;
        public int GoldBurstCount => goldBurstCount;
        public int GoldCoinCount => goldCoinCount;
        public float GoldCoinSize => goldCoinSize;
        public float GoldCoinFlySeconds => goldCoinFlySeconds;
        public float GoldCoinStaggerSeconds => goldCoinStaggerSeconds;
        public float GoldCoinArcPixels => goldCoinArcPixels;
        public float GoldFloatSeconds => goldFloatSeconds;
        public float GoldFloatPixels => goldFloatPixels;
        public float FacePopSeconds => facePopSeconds;
        public float FacePopScale => facePopScale;
        public Color EchoRingColor => echoRingColor;
        public float EchoRingSeconds => echoRingSeconds;
        public float EchoRingScale => echoRingScale;
        public float EchoRingThickness => echoRingThickness;
        public Color WildFlashColor => wildFlashColor;
        public float WildPopSeconds => wildPopSeconds;
        public float WildPopScale => wildPopScale;
        public int WildSparkCount => wildSparkCount;
    }

    /// <summary>
    /// The juice of the Recruit dice. A throw: a shuffle, then the <see cref="DiceThrowShow"/>. A claim: the die
    /// flashes and its unit flies to the bench, landing with a thud; a pair's or triple's unit carries a "+1 rank" tag.
    /// A special face plays its own claim (<see cref="FaceClaimEffects"/>): a Gold face's coins fly to the gold counter, a
    /// Gear face's piece to the Armory, an Echo face rings. A pass: the units drop away with a soft click. A rethrow: the button pops with a coin sound and the old units
    /// spin away. A Hold tag pops with a click. A used roll's pip swells as it goes out. Copies of the units showing
    /// (and their combos) are taken just before each dice action, since the state throws again at once.
    /// </summary>
    public sealed class DiceFeedback : IDisposable
    {
        private const string RANK_TAG_CLASS = "dice-rank-tag";

        private readonly BattleFlow loop;
        private readonly PrepState state;
        private readonly PanelEffects effects;
        private readonly DiceTrayView tray;
        private readonly ShopView shop;
        private readonly SlotViews views;
        private readonly SoundPlayer sounds;
        private readonly DiceFeedbackSettings settings;
        private readonly DiceThrowShow show;
        private readonly FaceClaimEffects faces;
        private readonly DiceCombo[] outgoingCombos = new DiceCombo[RunRules.DICE_COUNT];
        private readonly FaceKind?[] outgoingKinds = new FaceKind?[RunRules.DICE_COUNT];
        private VisualElement[] outgoing;
        private Slot? joined;
        private int goldBefore;
        private int armoryBefore;

        public DiceFeedback(BattleFlow loop, PanelEffects effects, DiceTrayView tray, ShopView shop, SlotViews views, SoundPlayer sounds, DiceFeedbackSettings settings, GoldCounter gold, GearFeedback gear)
        {
            this.loop = loop;
            state = loop.State;
            this.effects = effects;
            this.tray = tray;
            this.shop = shop;
            this.views = views;
            this.sounds = sounds;
            this.settings = settings;
            faces = new FaceClaimEffects(effects, gold, gear, sounds, settings);
            show = new DiceThrowShow(state, tray, effects, sounds, settings, faces);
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

        /// <summary>The prep screen has just appeared: the dice are thrown in when they have a throw.</summary>
        public void PrepShown()
        {
            PlayThrow();
        }

        /// <summary>Call just before a claim, pass or rethrow: the units showing are copied so they can leave in style, and what the dice show is noted for the claim.</summary>
        public void ActionStarting()
        {
            DiscardOutgoing();
            outgoing = tray.CopyFaceIcons(effects);
            for (int die = 0; die < outgoingCombos.Length; die++)
            {
                outgoingCombos[die] = state.Dice.ComboAt(die);
                outgoingKinds[die] = state.Dice.Shows(die) ? state.Dice.ThrownFace(die).Kind : (FaceKind?)null;
            }

            goldBefore = state.Gold;
            armoryBefore = state.Armory.Pieces.Count;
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

        /// <summary>A die was held or let go of: its Hold tag pops with a click.</summary>
        public void LockToggled(int die)
        {
            sounds.Play(SoundCue.LockClick);
            PanelMotion.Pop(tray.LockButton(die), settings.LockPopSeconds, settings.LockPopOvershoot);
        }

        private void HandleUnitJoined(Slot slot)
        {
            joined = slot;
        }

        private void HandleFaceClaimed(int die)
        {
            tray.PulsePip(state.Dice.RollsLeft);
            Rect area = tray.DieRect(die);
            effects.Flash(area, settings.ClaimFlashColor, settings.ClaimFlashSeconds);
            PlayFaceClaim(die, area);
            VisualElement ghost = outgoing?[die];
            if (ghost != null && joined.HasValue)
            {
                outgoing[die] = null;
                FlyToBench(ghost, joined.Value, outgoingCombos[die] != DiceCombo.None);
            }

            ReleaseOutgoing(Drop);
        }

        /// <summary>What the claimed die's special face does: a coin pile or crate swells off it, an Echo rings, gold flies to the counter and a piece to the Armory (a Gear pick opens its popup instead).</summary>
        private void PlayFaceClaim(int die, Rect area)
        {
            FaceKind? kind = outgoingKinds[die];
            if (kind == FaceKind.Gold || kind == FaceKind.Gear || kind == FaceKind.Training || kind == FaceKind.BigTraining)
            {
                faces.ArtPopped(kind.Value, tray.IconRect(die));
            }
            else if (kind == FaceKind.Echo)
            {
                faces.EchoClaimed(area);
            }

            IReadOnlyList<OwnedGear> armory = state.Armory.Pieces;
            if (kind == FaceKind.Gear && armory.Count > armoryBefore)
            {
                faces.GearGained(area, armory[armory.Count - 1]);
            }

            int gained = state.Gold - goldBefore;
            if (gained > 0)
            {
                faces.GoldGained(area, gained);
            }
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

            sounds.Play(SoundCue.Shuffle);
            show.Play();
        }

        /// <summary>The claimed unit's copy flies from its die to its bench slot, which stays empty until it lands; a combo's unit carries a "+1 rank" tag above it.</summary>
        private void FlyToBench(VisualElement ghost, Slot slot, bool hasRankBonus)
        {
            Label rankTag = hasRankBonus ? RankTag() : null;
            Rect from = new Rect(ghost.style.left.value.value, ghost.style.top.value.value, ghost.style.width.value.value, ghost.style.height.value.value);
            Rect slotRect = views.RectOf(slot);
            float size = Mathf.Min(slotRect.width, slotRect.height) * 0.7f;
            Rect to = new Rect(slotRect.center.x - size / 2f, slotRect.center.y - size / 2f, size, size);
            views.SetHeld(slot, true);
            if (rankTag != null)
            {
                rankTag.style.left = from.center.x;
                rankTag.style.top = from.yMin;
            }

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
                    if (rankTag != null)
                    {
                        rankTag.style.left = Mathf.Lerp(from.center.x, to.center.x, eased);
                        rankTag.style.top = Mathf.Lerp(from.yMin, to.yMin, eased);
                    }
                },
                () =>
                {
                    if (rankTag != null)
                    {
                        effects.Discard(rankTag);
                    }

                    effects.Release(ghost);
                    views.SetHeld(slot, false);
                    views.Pop(slot);
                    sounds.Play(SoundCue.Thud);
                });
        }

        /// <summary>The "+1 rank" tag, centred on its point (its left and top) and drawn above the flying unit.</summary>
        private Label RankTag()
        {
            var rankTag = new Label(GameText.Get("dice.rank_bonus"));
            rankTag.AddToClassList(RANK_TAG_CLASS);
            effects.Adopt(rankTag);
            rankTag.style.translate = new Translate(Length.Percent(-50f), Length.Percent(-100f));
            return rankTag;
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
