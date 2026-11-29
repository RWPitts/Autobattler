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

        [SerializeField, Tooltip("Healing a Wounded unit.")]
        private HealFeedbackSettings heal = new HealFeedbackSettings();

        [SerializeField, Tooltip("The Recruit dice: throws, claims, passes and rethrows.")]
        private DiceFeedbackSettings dice = new DiceFeedbackSettings();

        public GoldCounterSettings Gold => gold;
        public XpBarSettings Xp => xp;
        public PlacementSettings Placement => placement;
        public ShopFeedbackSettings Shop => shop;
        public ReleaseFeedbackSettings Release => release;
        public TrainFeedbackSettings Train => train;
        public LevelUpSettings LevelUp => levelUp;
        public FailureFeedbackSettings Failure => failure;
        public HeartsFeedbackSettings Hearts => hearts;
        public HealFeedbackSettings Heal => heal;
        public DiceFeedbackSettings Dice => dice;
    }
}
