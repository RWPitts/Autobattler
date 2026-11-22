using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The stun and root on one unit. A status applied on tick t for n ticks is active on ticks t+1 to t+n and
    /// ends at the end of tick t+n. Applying it again extends it; it never stacks.
    /// </summary>
    internal sealed class StatusEffects
    {
        private const int INACTIVE = -1;

        private readonly int[] lastActiveTicks = { INACTIVE, INACTIVE };

        public bool IsActive(StatusKind kind, int tick)
        {
            return tick <= lastActiveTicks[(int)kind];
        }

        public bool IsStunned(int tick)
        {
            return IsActive(StatusKind.Stun, tick);
        }

        public bool CanMove(int tick)
        {
            return !IsActive(StatusKind.Stun, tick) && !IsActive(StatusKind.Root, tick);
        }

        public void Apply(StatusKind kind, int tick, int ticks)
        {
            int index = (int)kind;
            lastActiveTicks[index] = Math.Max(lastActiveTicks[index], tick + ticks);
        }

        /// <summary>Clears the status and returns true if it wears off at the end of this tick.</summary>
        public bool EndIfExpired(StatusKind kind, int tick)
        {
            int index = (int)kind;
            if (lastActiveTicks[index] != tick)
            {
                return false;
            }

            lastActiveTicks[index] = INACTIVE;
            return true;
        }
    }
}
