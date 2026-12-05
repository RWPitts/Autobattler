using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Maps the playback clock onto an attack or cast clip so the clip's own hit moment (the bow's release, the blow, the
    /// spell) lands exactly when the fight shows the shot leaving or the hit landing. Over the lead the clip runs from its
    /// start to its hit moment; over the follow-through it runs from there to its end.
    /// </summary>
    public static class ActionClipTime
    {
        /// <summary>Returned by <see cref="At"/> when the clock is outside the window: the unit shows another animation.</summary>
        public const float OUTSIDE = -1f;

        /// <summary>Keeps the last clip time just short of the end, where a looping clip would wrap back to its start.</summary>
        public const float END_MARGIN = 0.001f;

        /// <summary>When the window opens for a hit at <paramref name="hitTime"/>: <paramref name="leadSeconds"/> earlier, but never before the fight starts.</summary>
        public static float StartTime(float hitTime, float leadSeconds)
        {
            return Mathf.Max(0f, hitTime - leadSeconds);
        }

        /// <summary>
        /// The clip time to show at playback time <paramref name="now"/> for a window opened at <paramref name="startTime"/>
        /// whose hit is at <paramref name="hitTime"/>, or <see cref="OUTSIDE"/> before the window opens or after its
        /// follow-through ends.
        /// </summary>
        /// <param name="clipHitTime">The clip's own hit moment, in clip seconds.</param>
        /// <param name="clipLength">The clip's length, in clip seconds.</param>
        public static float At(float now, float startTime, float hitTime, float followThroughSeconds, float clipHitTime, float clipLength)
        {
            if (now < startTime)
            {
                return OUTSIDE;
            }

            if (now <= hitTime)
            {
                float lead = hitTime - startTime;
                return lead > 0f ? clipHitTime * (now - startTime) / lead : clipHitTime;
            }

            float progress = followThroughSeconds > 0f ? (now - hitTime) / followThroughSeconds : 1f;
            if (progress > 1f)
            {
                return OUTSIDE;
            }

            float lastTime = Mathf.Max(clipHitTime, clipLength - END_MARGIN);
            return Mathf.Lerp(clipHitTime, lastTime, progress);
        }
    }
}
