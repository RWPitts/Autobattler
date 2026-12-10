using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The statuses on one unit (see <see cref="StatusKind"/>). A status applied on tick t for n ticks is active on ticks t+1 to
    /// t+n and ends at the end of tick t+n. Applying it again extends it; it never stacks.
    /// </summary>
    internal sealed class StatusEffects
    {
        private const int INACTIVE = -1;

        private readonly int[] lastActiveTicks = NewInactiveTicks();

        public bool IsActive(StatusKind kind, int tick)
        {
            return tick <= lastActiveTicks[(int)kind];
        }

        /// <summary>Stunned or frozen: no moving, attacking or casting.</summary>
        public bool CannotAct(int tick)
        {
            return IsActive(StatusKind.Stun, tick) || IsActive(StatusKind.Freeze, tick);
        }

        public bool CanMove(int tick)
        {
            return !CannotAct(tick) && !IsActive(StatusKind.Root, tick);
        }

        public bool IsHexed(int tick)
        {
            return IsActive(StatusKind.Hex, tick);
        }

        /// <summary>Charmed: no attacking or casting, though it still moves and picks targets.</summary>
        public bool IsCharmed(int tick)
        {
            return IsActive(StatusKind.Charm, tick);
        }

        public void Apply(StatusKind kind, int tick, int ticks)
        {
            int index = (int)kind;
            lastActiveTicks[index] = Math.Max(lastActiveTicks[index], tick + ticks);
        }

        /// <summary>Clears the status at once (a cleanse or an immunity) and returns true if it was active.</summary>
        public bool End(StatusKind kind, int tick)
        {
            if (!IsActive(kind, tick))
            {
                return false;
            }

            lastActiveTicks[(int)kind] = INACTIVE;
            return true;
        }

        /// <summary>Clears every status at once, with no events (a unit coming back to life).</summary>
        public void Clear()
        {
            Array.Fill(lastActiveTicks, INACTIVE);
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

        private static int[] NewInactiveTicks()
        {
            var ticks = new int[Enum.GetValues(typeof(StatusKind)).Length];
            Array.Fill(ticks, INACTIVE);
            return ticks;
        }
    }
}
