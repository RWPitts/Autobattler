using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>
    /// Keeps one unit's floating numbers from piling onto one spot. A new number starts one line higher than the
    /// newest number of the same unit that is still showing (counting how far that one has already risen). After
    /// <c>maxLines</c> numbers in a row the stack wraps back to the base position. Times are real seconds, heights
    /// and distances are world units.
    /// </summary>
    public sealed class NumberStack
    {
        private readonly int maxLines;
        private readonly float lifetimeSeconds;
        private readonly float riseDistance;
        private readonly List<Entry> entries = new List<Entry>();

        public NumberStack(int maxLines, float lifetimeSeconds, float riseDistance)
        {
            this.maxLines = maxLines;
            this.lifetimeSeconds = lifetimeSeconds;
            this.riseDistance = riseDistance;
        }

        /// <summary>How much of the rise a number has done at <paramref name="progress"/> (0 to 1 of its life): fast at first, then slowing.</summary>
        public static float RiseFraction(float progress)
        {
            float left = 1f - progress;
            return 1f - left * left;
        }

        /// <summary>
        /// Records a new number of <paramref name="owner"/> at time <paramref name="now"/> and returns how far above the
        /// base position it starts. <paramref name="height"/> is the number's line height, so big numbers get more room.
        /// </summary>
        public float Claim(object owner, float now, float height)
        {
            entries.RemoveAll(entry => now - entry.StartTime >= lifetimeSeconds);

            int level = 0;
            float startOffset = 0f;
            Entry? newest = FindNewest(owner);
            if (newest.HasValue && newest.Value.Level + 1 < maxLines)
            {
                Entry previous = newest.Value;
                float previousOffset = previous.StartOffset + riseDistance * RiseFraction((now - previous.StartTime) / lifetimeSeconds);
                level = previous.Level + 1;
                startOffset = previousOffset + (previous.Height + height) / 2f;
            }

            entries.Add(new Entry(owner, level, startOffset, now, height));
            return startOffset;
        }

        public void Clear()
        {
            entries.Clear();
        }

        private Entry? FindNewest(object owner)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(entries[i].Owner, owner))
                {
                    return entries[i];
                }
            }

            return null;
        }

        private readonly struct Entry
        {
            public Entry(object owner, int level, float startOffset, float startTime, float height)
            {
                Owner = owner;
                Level = level;
                StartOffset = startOffset;
                StartTime = startTime;
                Height = height;
            }

            public object Owner { get; }
            public int Level { get; }
            public float StartOffset { get; }
            public float StartTime { get; }
            public float Height { get; }
        }
    }
}
