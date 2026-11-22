using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>
    /// Keeps a burst of identical sounds from stacking into noise: at most <c>maxStarts</c> starts of the same sound
    /// within <c>windowSeconds</c>. Times are real seconds.
    /// </summary>
    public sealed class SoundThrottle
    {
        private readonly int maxStarts;
        private readonly float windowSeconds;
        private readonly Dictionary<int, Queue<float>> recentStarts = new Dictionary<int, Queue<float>>();

        public SoundThrottle(int maxStarts, float windowSeconds)
        {
            this.maxStarts = maxStarts;
            this.windowSeconds = windowSeconds;
        }

        /// <summary>True, and the start is recorded, when sound <paramref name="soundId"/> may start at time <paramref name="now"/>.</summary>
        public bool TryStart(int soundId, float now)
        {
            if (!recentStarts.TryGetValue(soundId, out Queue<float> starts))
            {
                starts = new Queue<float>();
                recentStarts[soundId] = starts;
            }

            while (starts.Count > 0 && now - starts.Peek() >= windowSeconds)
            {
                starts.Dequeue();
            }

            if (starts.Count >= maxStarts)
            {
                return false;
            }

            starts.Enqueue(now);
            return true;
        }

        public void Clear()
        {
            recentStarts.Clear();
        }
    }
}
