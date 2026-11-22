using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>The one place where simulation ticks become seconds of playback time.</summary>
    public static class BattleTime
    {
        public static float TickToSeconds(int tick)
        {
            return tick / (float)SimulationRules.TICKS_PER_SECOND;
        }
    }
}
