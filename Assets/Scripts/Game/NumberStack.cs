using System;
using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>A number's place in a <see cref="NumberStack"/>: how far above the base it started.</summary>
    public sealed class StackSlot
    {
        internal StackSlot(object owner, int level, float offset, float startTime, float height, float expiresAt)
        {
            Owner = owner;
            Level = level;
            Offset = offset;
            StartTime = startTime;
            Height = height;
            ExpiresAt = expiresAt;
        }

        /// <summary>How far above the base position the number started, in world units.</summary>
        public float Offset { get; }

        internal object Owner { get; }
        internal int Level { get; }
        internal float StartTime { get; }
        internal float Height { get; }
        internal float ExpiresAt { get; set; }
    }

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
        private readonly List<StackSlot> slots = new List<StackSlot>();

        public NumberStack(int maxLines, float lifetimeSeconds, float riseDistance)
        {
            this.maxLines = maxLines;
            this.lifetimeSeconds = lifetimeSeconds;
            this.riseDistance = riseDistance;
        }

        /// <summary>How much of the rise a number has done at <paramref name="progress"/> (0 to 1 of its rise): fast at first, then slowing.</summary>
        public static float RiseFraction(float progress)
        {
            float left = 1f - progress;
            return 1f - left * left;
        }

        /// <summary>
        /// Records a new number of <paramref name="owner"/> at time <paramref name="now"/> and returns its slot.
        /// <paramref name="height"/> is the number's line height, so big numbers get more room.
        /// </summary>
        public StackSlot Claim(object owner, float now, float height)
        {
            slots.RemoveAll(slot => now >= slot.ExpiresAt);

            int level = 0;
            float startOffset = 0f;
            StackSlot previous = FindNewest(owner);
            if (previous != null && previous.Level + 1 < maxLines)
            {
                float progress = Math.Min(1f, (now - previous.StartTime) / lifetimeSeconds);
                float previousOffset = previous.Offset + riseDistance * RiseFraction(progress);
                level = previous.Level + 1;
                startOffset = previousOffset + (previous.Height + height) / 2f;
            }

            var created = new StackSlot(owner, level, startOffset, now, height, now + lifetimeSeconds);
            slots.Add(created);
            return created;
        }

        /// <summary>Keeps a slot's number counted as showing for another lifetime from <paramref name="now"/>, for a number that was refreshed.</summary>
        public void Extend(StackSlot slot, float now)
        {
            slot.ExpiresAt = now + lifetimeSeconds;
        }

        public void Clear()
        {
            slots.Clear();
        }

        private StackSlot FindNewest(object owner)
        {
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(slots[i].Owner, owner))
                {
                    return slots[i];
                }
            }

            return null;
        }
    }
}
