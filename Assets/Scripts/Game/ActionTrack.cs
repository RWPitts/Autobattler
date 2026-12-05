using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>
    /// The attack and cast animations one character plays in a fight, read on the playback clock. Knowing the next
    /// window, a follow-through is cut short so the clip ends just as the next action starts, and a short gap holds the
    /// last pose rather than flashing back to idle.
    /// </summary>
    public sealed class ActionTrack
    {
        private IReadOnlyList<ActionWindow> windows = System.Array.Empty<ActionWindow>();
        private int index;

        public void Set(IReadOnlyList<ActionWindow> actionWindows)
        {
            windows = actionWindows ?? System.Array.Empty<ActionWindow>();
            index = 0;
        }

        public void Clear()
        {
            Set(null);
        }

        /// <summary>
        /// The clip and clip time to show at playback time <paramref name="now"/>, or <see cref="ActionClipTime.OUTSIDE"/>
        /// when no action is showing (or its clip is missing).
        /// </summary>
        /// <param name="holdSeconds">The longest gap between one action's follow-through and the next action that holds the last pose.</param>
        public float ClipTimeAt(float now, ClipTiming attack, ClipTiming skill, float followThroughSeconds, float holdSeconds, out ClipTiming clip)
        {
            clip = default;
            if (windows.Count == 0)
            {
                return ActionClipTime.OUTSIDE;
            }

            while (index > 0 && windows[index].Start > now)
            {
                index--;
            }

            while (index + 1 < windows.Count && windows[index + 1].Start <= now)
            {
                index++;
            }

            ActionWindow window = windows[index];
            clip = window.IsCast ? skill : attack;
            if (window.Start > now || !clip.Exists)
            {
                return ActionClipTime.OUTSIDE;
            }

            float nextStart = index + 1 < windows.Count ? windows[index + 1].Start : float.PositiveInfinity;
            float followThrough = ActionClipTime.FollowThrough(window.Hit, followThroughSeconds, nextStart);
            float clipTime = ActionClipTime.At(now, window.Start, window.Hit, followThrough, clip.HitTime, clip.Length);
            if (clipTime == ActionClipTime.OUTSIDE && nextStart - (window.Hit + followThrough) <= holdSeconds)
            {
                clipTime = ActionClipTime.LastTime(clip.HitTime, clip.Length);
            }

            return clipTime;
        }
    }
}
