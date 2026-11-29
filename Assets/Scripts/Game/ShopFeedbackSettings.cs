using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>How the prep row's buttons swell when pressed.</summary>
    [Serializable]
    public sealed class ShopFeedbackSettings
    {
        [SerializeField, Min(1f), Tooltip("How much bigger a pressed button swells (1.12 is 12 percent).")]
        private float buttonPopScale = 1.12f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the swell of a pressed button lasts, for Rethrow and Buy XP.")]
        private float buttonPopSeconds = 0.2f;

        public float ButtonPopScale => buttonPopScale;
        public float ButtonPopSeconds => buttonPopSeconds;
    }
}
