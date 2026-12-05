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

            if (now > hitTime + followThroughSeconds)
            {
                return OUTSIDE;
            }

            return Mathf.Lerp(clipHitTime, LastTime(clipHitTime, clipLength), (now - hitTime) / followThroughSeconds);
        }

        /// <summary>The clip's last pose, where the follow-through ends: just short of the end, where a looping clip would wrap.</summary>
        public static float LastTime(float clipHitTime, float clipLength)
        {
            return Mathf.Max(clipHitTime, clipLength - END_MARGIN);
        }

        /// <summary>
        /// The follow-through of a hit at <paramref name="hitTime"/>: <paramref name="followThroughSeconds"/>, or less when
        /// the unit's next action starts sooner, so the clip has reached its end when the next one begins.
        /// </summary>
        public static float FollowThrough(float hitTime, float followThroughSeconds, float nextStartTime)
        {
            return Mathf.Clamp(nextStartTime - hitTime, 0f, followThroughSeconds);
        }
    }
}
