using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>
    /// Thins out the callouts of frequent capstones: a unit calls its capstone out at most once every
    /// <see cref="Seconds"/> of playback time. Each unit counts on its own.
    /// </summary>
    public sealed class CapstoneTellThrottle
    {
        private readonly Dictionary<int, float> lastCallout = new Dictionary<int, float>();

        public CapstoneTellThrottle(float seconds)
        {
            Seconds = seconds;
        }

        /// <summary>Playback seconds a unit waits between two callouts.</summary>
        public float Seconds { get; set; }

        /// <summary>True when this unit may call out now (and then counts it); false within <see cref="Seconds"/> of its last callout.</summary>
        public bool ShouldCallOut(int unitId, float time)
        {
            if (lastCallout.TryGetValue(unitId, out float last) && time - last < Seconds)
            {
                return false;
            }

            lastCallout[unitId] = time;
            return true;
        }

        /// <summary>Forgets every callout, for a new fight or a replay.</summary>
        public void Reset()
        {
            lastCallout.Clear();
        }
    }
}
