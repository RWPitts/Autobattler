using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Autobattler
{
    /// <summary>How a refused action shakes the part of the screen it was about.</summary>
    [Serializable]
    public sealed class FailureFeedbackSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds the shake of a refused action lasts.")]
        private float shakeSeconds = 0.25f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, the gold counter, bench or counter shakes sideways when an action is refused.")]
        private float shakePixels = 9f;

        public float ShakeSeconds => shakeSeconds;
        public float ShakePixels => shakePixels;
    }

    /// <summary>How the traits panel answers when a trait reaches a new breakpoint: its row swells and the new breakpoint's chip pops and glows.</summary>
    [Serializable]
    public sealed class TraitFeedbackSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds the row of a trait that reached a new breakpoint takes to swell and settle.")]
        private float rowPulseSeconds = 0.35f;

        [SerializeField, Min(1f), Tooltip("How much bigger the row swells at the top of its pulse.")]
        private float rowPulseScale = 1.12f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the newly reached breakpoint's chip takes to pop in.")]
        private float chipPopSeconds = 0.35f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the newly reached chip swells before it settles.")]
        private float chipPopOvershoot = 1.7f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the newly reached chip keeps its bright glow.")]
        private float chipGlowSeconds = 0.9f;

        public float RowPulseSeconds => rowPulseSeconds;
        public float RowPulseScale => rowPulseScale;
        public float ChipPopSeconds => chipPopSeconds;
        public float ChipPopOvershoot => chipPopOvershoot;
        public float ChipGlowSeconds => chipGlowSeconds;
    }

    /// <summary>How gear answers on the prep screen: pictures flying to their new place, pops, the sale's gold and the gear shop's cards.</summary>
    [Serializable]
    public sealed class GearFeedbackSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds a piece's picture takes to fly to its new place (a bought piece to the Armory, an equipped one to its unit).")]
        private float flightSeconds = 0.3f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, a flying picture bows sideways from a straight line at the middle of its flight.")]
        private float flightArcPixels = 40f;

        [SerializeField, Min(8f), Tooltip("Pixels across of a flying picture (the Armory chip's size).")]
        private float pictureSize = 44f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds an Armory chip or gear pip takes to pop in when a piece lands on it.")]
        private float popSeconds = 0.3f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size a landing chip or pip swells before it settles.")]
        private float popOvershoot = 1.6f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a sold piece's picture takes to shrink away where it was dropped.")]
        private float sellShrinkSeconds = 0.25f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds the sale's gold (\"+2g\") rises and fades.")]
        private float sellFloatSeconds = 0.9f;

        [SerializeField, Min(0f), Tooltip("Pixels the sale's gold rises.")]
        private float sellFloatPixels = 90f;

        [SerializeField, Tooltip("The colour of the sale's gold number.")]
        private Color goldColor = new Color(0.949f, 0.702f, 0.239f, 1f);

        [SerializeField, Tooltip("The flash over a gear shop card as it is bought and goes empty.")]
        private Color buyFlashColor = new Color(1f, 0.97f, 0.88f, 0.9f);

        [SerializeField, Min(0.01f), Tooltip("Real seconds the flash over a bought card takes to fade.")]
        private float buyFlashSeconds = 0.3f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a dragged picture takes to snap back where it came from when the drop is refused or lands nowhere.")]
        private float snapBackSeconds = 0.18f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds one gear shop card takes to flip open after a Reroll.")]
        private float cardFlipSeconds = 0.18f;

        [SerializeField, Min(0f), Tooltip("Real seconds between one card's flip and the next one's after a Reroll.")]
        private float cardStaggerSeconds = 0.07f;

        [SerializeField, Min(1f), Tooltip("How much bigger the gear shop's cards swell when Freeze is pressed.")]
        private float freezePulseScale = 1.05f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the Gear pick popup's panel takes to pop in when a Gear pair or triple opens it.")]
        private float pickPopupPopSeconds = 0.3f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the Gear pick panel swells as it pops in.")]
        private float pickPopupOvershoot = 1.08f;

        [SerializeField, Tooltip("The glow (border and face) of the Gear pick card that was picked.")]
        private Color pickGlowColor = new Color(1f, 0.84f, 0.35f, 1f);

        [SerializeField, Min(1f), Tooltip("How much bigger the picked Gear pick card swells as it glows.")]
        private float pickPulseScale = 1.08f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the picked card glows while the other cards fade, before its piece flies to the Armory.")]
        private float pickGlowSeconds = 0.3f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the Gear pick popup takes to fade away while the piece flies.")]
        private float pickCloseSeconds = 0.25f;

        public float FlightSeconds => flightSeconds;
        public float FlightArcPixels => flightArcPixels;
        public float PictureSize => pictureSize;
        public float PopSeconds => popSeconds;
        public float PopOvershoot => popOvershoot;
        public float SellShrinkSeconds => sellShrinkSeconds;
        public float SellFloatSeconds => sellFloatSeconds;
        public float SellFloatPixels => sellFloatPixels;
        public Color GoldColor => goldColor;
        public Color BuyFlashColor => buyFlashColor;
        public float BuyFlashSeconds => buyFlashSeconds;
        public float SnapBackSeconds => snapBackSeconds;
        public float CardFlipSeconds => cardFlipSeconds;
        public float CardStaggerSeconds => cardStaggerSeconds;
        public float FreezePulseScale => freezePulseScale;
        public float PickPopupPopSeconds => pickPopupPopSeconds;
        public float PickPopupOvershoot => pickPopupOvershoot;
        public Color PickGlowColor => pickGlowColor;
        public float PickPulseScale => pickPulseScale;
        public float PickGlowSeconds => pickGlowSeconds;
        public float PickCloseSeconds => pickCloseSeconds;
    }

    /// <summary>The feedback of the prep tools that boons give: Retrain's branch switch and Field Forge's combine.</summary>
    [Serializable]
    public sealed class BoonToolFeedbackSettings
    {
        [SerializeField, Tooltip("The particles around a retrained unit.")]
        private Color retrainColor = new Color(1f, 0.827f, 0.431f, 1f);

        [SerializeField, Tooltip("The sparks over a piece made by Field Forge.")]
        private Color forgeColor = new Color(1f, 0.72f, 0.3f, 1f);

        [SerializeField, Min(0), Tooltip("Particles thrown out of a retrained unit or a forged piece.")]
        private int burstCount = 16;

        [SerializeField, Min(0f), Tooltip("Pixels per second of the fastest particle.")]
        private float burstSpeed = 220f;

        [SerializeField, Min(1f), Tooltip("Pixels across of a particle.")]
        private float burstSize = 9f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a particle lasts.")]
        private float burstSeconds = 0.6f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a forged piece takes to pop in.")]
        private float popSeconds = 0.4f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size a forged piece swells before it settles.")]
        private float popOvershoot = 1.4f;

        public Color RetrainColor => retrainColor;
        public Color ForgeColor => forgeColor;
        public int BurstCount => burstCount;
        public float BurstSpeed => burstSpeed;
        public float BurstSize => burstSize;
        public float BurstSeconds => burstSeconds;
        public float PopSeconds => popSeconds;
        public float PopOvershoot => popOvershoot;
    }

    /// <summary>Every tuning value of the prep screen's feedback (juice), grouped by what it is for. It sits on the <see cref="PrepScreen"/> component.</summary>
    [Serializable]
    public sealed class PrepFeedbackSettings
    {
        [SerializeField, Tooltip("The gold counter: how it counts and flashes.")]
        private GoldCounterSettings gold = new GoldCounterSettings();

        [SerializeField, Tooltip("The XP bar: how it fills and flashes.")]
        private XpBarSettings xp = new XpBarSettings();

        [SerializeField, Tooltip("Units arriving on the bench or board, and the highlight under a dragged unit.")]
        private PlacementSettings placement = new PlacementSettings();

        [SerializeField, Tooltip("The prep row: how its buttons swell when pressed.")]
        private ShopFeedbackSettings shop = new ShopFeedbackSettings();

        [SerializeField, FormerlySerializedAs("sell"), Tooltip("A released unit leaving.")]
        private ReleaseFeedbackSettings release = new ReleaseFeedbackSettings();

        [SerializeField, Tooltip("Training a unit with a copy, and the rank-up it can cause.")]
        private TrainFeedbackSettings train = new TrainFeedbackSettings();

        [SerializeField, Tooltip("A party level-up.")]
        private LevelUpSettings levelUp = new LevelUpSettings();

        [SerializeField, Tooltip("A refused action.")]
        private FailureFeedbackSettings failure = new FailureFeedbackSettings();

        [SerializeField, Tooltip("The hearts counter of the top bar (a run only).")]
        private HeartsFeedbackSettings hearts = new HeartsFeedbackSettings();

        [SerializeField, Tooltip("The Recruit dice: throws, claims, passes and rethrows.")]
        private DiceFeedbackSettings dice = new DiceFeedbackSettings();

        [SerializeField, Tooltip("Gear: buying, equipping, taking off, selling, and the gear shop's Reroll and Freeze.")]
        private GearFeedbackSettings gear = new GearFeedbackSettings();

        [SerializeField, Tooltip("A trait reaching a new breakpoint on the traits panel.")]
        private TraitFeedbackSettings traits = new TraitFeedbackSettings();

        [SerializeField, Tooltip("The prep tools of boons: Retrain and Field Forge.")]
        private BoonToolFeedbackSettings boonTools = new BoonToolFeedbackSettings();

        public GoldCounterSettings Gold => gold;
        public XpBarSettings Xp => xp;
        public PlacementSettings Placement => placement;
        public ShopFeedbackSettings Shop => shop;
        public ReleaseFeedbackSettings Release => release;
        public TrainFeedbackSettings Train => train;
        public LevelUpSettings LevelUp => levelUp;
        public FailureFeedbackSettings Failure => failure;
        public HeartsFeedbackSettings Hearts => hearts;
        public DiceFeedbackSettings Dice => dice;
        public GearFeedbackSettings Gear => gear;
        public TraitFeedbackSettings Traits => traits;
        public BoonToolFeedbackSettings BoonTools => boonTools;
    }
}
