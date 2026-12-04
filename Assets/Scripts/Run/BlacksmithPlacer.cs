using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Puts <see cref="RunRules.MIN_BLACKSMITHS"/> to <see cref="RunRules.MAX_BLACKSMITHS"/> blacksmiths on random stops
    /// of floors <see cref="RunRules.BLACKSMITH_FIRST_FLOOR"/> to <see cref="RunRules.BLACKSMITH_LAST_FLOOR"/> that have no
    /// type yet (after the elites, before the other types are rolled).
    /// </summary>
    internal static class BlacksmithPlacer
    {
        public static void Place(MapBlueprint map, SeededRandom random)
        {
            List<StopDraft> free = FreeStops(map);
            int count = RunRules.MIN_BLACKSMITHS + random.NextInt(RunRules.MAX_BLACKSMITHS - RunRules.MIN_BLACKSMITHS + 1);
            for (int placed = 0; placed < count && free.Count > 0; placed++)
            {
                int pick = random.NextInt(free.Count);
                free[pick].Type = StopType.Blacksmith;
                free.RemoveAt(pick);
            }
        }

        private static List<StopDraft> FreeStops(MapBlueprint map)
        {
            var free = new List<StopDraft>();
            for (int floor = RunRules.BLACKSMITH_FIRST_FLOOR; floor <= RunRules.BLACKSMITH_LAST_FLOOR; floor++)
            {
                foreach (StopDraft stop in map.Floor(floor))
                {
                    if (!stop.Type.HasValue)
                    {
                        free.Add(stop);
                    }
                }
            }

            return free;
        }
    }
}
