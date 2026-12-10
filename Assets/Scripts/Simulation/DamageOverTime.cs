namespace Autobattler.Simulation
{
    /// <summary>
    /// The timing of a damage over time on one unit (a poison or a burn): who started it, the damage of each pulse, and when
    /// it pulses and ends. Started on tick t, it is active from t to t + duration, pulses every pulse interval after t, and
    /// ends at the end of tick t + duration. A new one replaces the old one (never stacked) and starts its pulses over.
    /// </summary>
    internal sealed class DamageOverTime
    {
        private const int INACTIVE = -1;

        private readonly int pulseInterval;
        private int startTick;
        private int lastTick = INACTIVE;

        public DamageOverTime(int duration, int pulseInterval)
        {
            Duration = duration;
            this.pulseInterval = pulseInterval;
        }

        /// <summary>How many ticks it lasts after the tick it started on.</summary>
        public int Duration { get; }

        /// <summary>Who started it last, and the damage of each pulse (already scaled by that unit's rank). Only meaningful while active.</summary>
        public BattleUnit Source { get; private set; }

        public int PerPulse { get; private set; }

        public bool IsActive(int tick)
        {
            return tick <= lastTick;
        }

        /// <summary>Starts it from <paramref name="tick"/>, replacing any already there.</summary>
        public void Start(BattleUnit source, int perPulse, int tick)
        {
            Source = source;
            PerPulse = perPulse;
            startTick = tick;
            lastTick = tick + Duration;
        }

        /// <summary>True on the ticks it pulses: every pulse interval after it started, until it ends.</summary>
        public bool IsPulseDue(int tick)
        {
            return IsActive(tick) && tick > startTick && (tick - startTick) % pulseInterval == 0;
        }

        /// <summary>Clears it at once (a cleanse) and returns true if it was active.</summary>
        public bool End(int tick)
        {
            if (!IsActive(tick))
            {
                return false;
            }

            lastTick = INACTIVE;
            return true;
        }

        /// <summary>Clears it and returns true if it wears off at the end of this tick.</summary>
        public bool EndIfExpired(int tick)
        {
            if (lastTick != tick)
            {
                return false;
            }

            lastTick = INACTIVE;
            return true;
        }
    }
}
