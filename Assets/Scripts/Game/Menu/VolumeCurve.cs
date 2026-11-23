using UnityEngine;

namespace Autobattler
{
    /// <summary>Turns a volume slider (0 to 100) into the decibels the audio mixer wants. 100 is full volume (0 dB), 50 is about -6 dB, and 0 is the mute floor.</summary>
    public static class VolumeCurve
    {
        /// <summary>The mixer's own floor: the level at which a group is silent.</summary>
        public const float MUTE_DECIBELS = -80f;

        public const int MAX_PERCENT = 100;

        public static float ToDecibels(int percent)
        {
            int clamped = Mathf.Clamp(percent, 0, MAX_PERCENT);
            if (clamped == 0)
            {
                return MUTE_DECIBELS;
            }

            return Mathf.Max(20f * Mathf.Log10(clamped / (float)MAX_PERCENT), MUTE_DECIBELS);
        }
    }
}
