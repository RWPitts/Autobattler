using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// A short effect that starts at a playback time and lasts a set number of playback seconds. It does nothing until
    /// <see cref="Begin"/> is called, and reads as inactive once it has run its course.
    /// </summary>
    public struct TimedEffect
    {
        private bool isRunning;
        private float startTime;
        private float seconds;

        public void Begin(float time, float durationSeconds)
        {
            isRunning = true;
            startTime = time;
            seconds = Mathf.Max(durationSeconds, 0.0001f);
        }

        public void Cancel()
        {
            isRunning = false;
        }

        /// <summary>How far the effect has run, from 0 to 1, or -1 when it is not running at playback time <paramref name="now"/>.</summary>
        public float Progress(float now)
        {
            if (!isRunning)
            {
                return -1f;
            }

            float progress = (now - startTime) / seconds;
            return progress < 0f || progress > 1f ? -1f : progress;
        }

        /// <summary>0 outside the effect, rising to 1 in the middle and back to 0: a sine arc.</summary>
        public float Arc(float now)
        {
            float progress = Progress(now);
            return progress < 0f ? 0f : Mathf.Sin(progress * Mathf.PI);
        }

        /// <summary>0 outside the effect; 1 at its start, falling to 0 at its end.</summary>
        public float FadeOut(float now)
        {
            float progress = Progress(now);
            return progress < 0f ? 0f : 1f - progress;
        }
    }
}
