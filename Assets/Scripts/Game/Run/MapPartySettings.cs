using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>How the party's views and effects on the map look: the same groups the prep screen tunes for its own.</summary>
    [Serializable]
    public sealed class MapPartySettings
    {
        [SerializeField, Tooltip("The bench and unit list's drop marks and the small motions of a unit landing.")]
        private PlacementSettings placement = new PlacementSettings();

        [SerializeField, Tooltip("How gear flies on and off a unit, and how a refused drop snaps back.")]
        private GearFeedbackSettings gear = new GearFeedbackSettings();

        [SerializeField, Tooltip("How a training looks: the copy flying in, the burst and the rank-up.")]
        private TrainFeedbackSettings train = new TrainFeedbackSettings();

        [SerializeField, Tooltip("How a released unit dissolves.")]
        private ReleaseFeedbackSettings release = new ReleaseFeedbackSettings();

        [SerializeField, Tooltip("How the Dice tab's faces lift, land, fly and refuse, and how its new-faces badge pops.")]
        private DiceTabFeedbackSettings diceTab = new DiceTabFeedbackSettings();

        [SerializeField, Min(0.1f), Tooltip("Real seconds between the swells of the star badge on a unit with a promotion pick open.")]
        private float badgePulseSeconds = 0.6f;

        public PlacementSettings Placement => placement;
        public GearFeedbackSettings Gear => gear;
        public TrainFeedbackSettings Train => train;
        public ReleaseFeedbackSettings Release => release;
        public DiceTabFeedbackSettings DiceTab => diceTab;
        public float BadgePulseSeconds => badgePulseSeconds;
    }
}
