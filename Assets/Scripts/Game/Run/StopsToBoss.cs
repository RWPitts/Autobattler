using Autobattler.Run;

namespace Autobattler
{
    /// <summary>How far the run is from its boss, as the top bars show it: "14 stops to the boss" at the start, "1 stop to the boss" on the last floor before it.</summary>
    public static class StopsToBoss
    {
        /// <param name="floor">The floor the run stands on, 0 at the start.</param>
        public static string Text(int floor)
        {
            int stops = RunRules.BOSS_FLOOR - floor;
            return stops == 1 ? GameText.Get("map.stops_to_boss_one") : GameText.Format("map.stops_to_boss", stops);
        }
    }
}
