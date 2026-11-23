using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>How the pause menu and the options open and close: a fade with a soft grow, kept short so nothing feels sluggish. All on real time, so it plays while the game is paused.</summary>
    [Serializable]
    public sealed class MenuFeedbackSettings
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds a menu card takes to fade and grow in.")]
        private float openSeconds = 0.15f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a menu card takes to fade and shrink out.")]
        private float closeSeconds = 0.12f;

        [SerializeField, Range(0.5f, 1f), Tooltip("The size a card starts at when it opens and ends at when it closes (1 is full size).")]
        private float cardScale = 0.92f;

        [SerializeField, Min(0f), Tooltip("Real seconds between two ticks while a volume slider is dragged, so the new level can be heard.")]
        private float sliderTickSeconds = 0.12f;

        public float OpenSeconds => openSeconds;
        public float CloseSeconds => closeSeconds;
        public float CardScale => cardScale;
        public float SliderTickSeconds => sliderTickSeconds;
    }
}
