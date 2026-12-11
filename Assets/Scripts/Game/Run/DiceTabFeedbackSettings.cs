using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>How the Dice tab's faces feel to move (<see cref="DiceTabFeedback"/>), and how its tab's new-faces badge pops.</summary>
    [Serializable]
    public sealed class DiceTabFeedbackSettings
    {
        [SerializeField, Min(1f), Tooltip("How much bigger a picked-up face's tile grows where it sits while its ghost is dragged.")]
        private float liftScale = 1.1f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a picked-up face's tile takes to lift.")]
        private float liftSeconds = 0.08f;

        [SerializeField, Min(1f), Tooltip("How much bigger than a tile the dragged ghost is drawn.")]
        private float ghostScale = 1.08f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds of the landing tile's squash-pop (it swells, dips and settles).")]
        private float landSeconds = 0.18f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the landing tile swells first.")]
        private float landPeakScale = 1.25f;

        [SerializeField, Range(0.5f, 1f), Tooltip("How much smaller than its size the landing tile dips after the swell.")]
        private float landDipScale = 0.9f;

        [SerializeField, Min(0), Tooltip("How many particles the landing throws out, in the landed face's colour.")]
        private int burstCount = 14;

        [SerializeField, Min(0f), Tooltip("Pixels per second the landing's particles start at.")]
        private float burstSpeed = 480f;

        [SerializeField, Min(1f), Tooltip("Pixels across of one landing particle.")]
        private float burstSize = 12f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds the landing's particles last.")]
        private float burstSeconds = 0.45f;

        [SerializeField, Tooltip("The landing burst's colour for a face with no class band (Wild, Gold, Gear, Echo, the Trainings).")]
        private Color specialBurstColor = new Color(0.949f, 0.702f, 0.239f, 1f);

        [SerializeField, Min(0.01f), Tooltip("Real seconds the replaced face takes to fly to where it ends up (its spare slot or the other die face).")]
        private float flightSeconds = 0.32f;

        [SerializeField, Min(0f), Tooltip("Pixels the replaced face's flight bows up from a straight line at its middle.")]
        private float flightArcPixels = 70f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the replaced face's tile takes to pop in when its flight lands.")]
        private float arrivePopSeconds = 0.25f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the arriving tile swells before it settles.")]
        private float arrivePopOvershoot = 1.3f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a die's net shakes when a drop on it is refused.")]
        private float shakeSeconds = 0.25f;

        [SerializeField, Min(0f), Tooltip("Pixels a refused die's net shakes to each side at first.")]
        private float shakePixels = 8f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the dragged ghost takes to glide back where it was picked up when the drop is refused or lands nowhere.")]
        private float snapBackSeconds = 0.18f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the Dice tab's new-faces badge takes to pop in when its count rises.")]
        private float badgePopSeconds = 0.3f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the new-faces badge swells as it pops in.")]
        private float badgePopOvershoot = 1.5f;

        public float LiftScale => liftScale;
        public float LiftSeconds => liftSeconds;
        public float GhostScale => ghostScale;
        public float LandSeconds => landSeconds;
        public float LandPeakScale => landPeakScale;
        public float LandDipScale => landDipScale;
        public int BurstCount => burstCount;
        public float BurstSpeed => burstSpeed;
        public float BurstSize => burstSize;
        public float BurstSeconds => burstSeconds;
        public Color SpecialBurstColor => specialBurstColor;
        public float FlightSeconds => flightSeconds;
        public float FlightArcPixels => flightArcPixels;
        public float ArrivePopSeconds => arrivePopSeconds;
        public float ArrivePopOvershoot => arrivePopOvershoot;
        public float ShakeSeconds => shakeSeconds;
        public float ShakePixels => shakePixels;
        public float SnapBackSeconds => snapBackSeconds;
        public float BadgePopSeconds => badgePopSeconds;
        public float BadgePopOvershoot => badgePopOvershoot;
    }
}
