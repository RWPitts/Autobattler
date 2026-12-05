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

        [SerializeField, Min(0.1f), Tooltip("Real seconds between the swells of the star badge on a unit that may pick its promotion branch.")]
        private float badgePulseSeconds = 0.6f;

        public PlacementSettings Placement => placement;
        public GearFeedbackSettings Gear => gear;
        public TrainFeedbackSettings Train => train;
        public ReleaseFeedbackSettings Release => release;
        public float BadgePulseSeconds => badgePulseSeconds;
    }
}
