using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// Thins out the callouts of frequent capstones: a unit calls a capstone out at most once every
    /// <see cref="Seconds"/> of playback time. Each unit counts each of its capstones on its own (a Legend unit has two).
    /// </summary>
    public sealed class CapstoneTellThrottle
    {
        private readonly Dictionary<(int Unit, ClassCapstone Capstone), float> lastCallout = new Dictionary<(int, ClassCapstone), float>();

        public CapstoneTellThrottle(float seconds)
        {
            Seconds = seconds;
        }

        /// <summary>Playback seconds a unit waits between two callouts of one capstone.</summary>
        public float Seconds { get; set; }

        /// <summary>True when this unit may call this capstone out now (and then counts it); false within <see cref="Seconds"/> of its last callout of it.</summary>
        public bool ShouldCallOut(int unitId, ClassCapstone capstone, float time)
        {
            if (lastCallout.TryGetValue((unitId, capstone), out float last) && time - last < Seconds)
            {
                return false;
            }

            lastCallout[(unitId, capstone)] = time;
            return true;
        }

        /// <summary>Forgets every callout, for a new fight or a replay.</summary>
        public void Reset()
        {
            lastCallout.Clear();
        }
    }
}
