using System;
using System.Linq;

namespace Autobattler.Run
{
    /// <summary>
    /// The map rules that a drawn map can still break: the safest path from floor 1 to the boss meets exactly 1 elite and
    /// the riskiest 3 or 4, every stop of floor 4 can reach a merchant in floors 5 to 10, and fights are 40 to 60 percent
    /// of the stops before the boss, and there are 1 or 2 blacksmiths, all on floors 4 to 12. (Floor sizes, links, fight-only floors, the camp floor and the elites staying off
    /// whole floors hold by construction; the tests check them too.)
    /// </summary>
    internal static class MapChecker
    {
        public static bool IsValid(ActMap map)
        {
            return ElitesOnPathsInRange(map) && EveryFloorFourStopReachesMerchant(map) && FightShareInRange(map) && BlacksmithsInRange(map);
        }

        /// <summary>Whether the map has <see cref="RunRules.MIN_BLACKSMITHS"/> to <see cref="RunRules.MAX_BLACKSMITHS"/> blacksmiths, none outside floors 4 to 12.</summary>
        public static bool BlacksmithsInRange(ActMap map)
        {
            int blacksmiths = 0;
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    if (stop.Type != StopType.Blacksmith)
                    {
                        continue;
                    }

                    if (floor < RunRules.BLACKSMITH_FIRST_FLOOR || floor > RunRules.BLACKSMITH_LAST_FLOOR)
                    {
                        return false;
                    }

                    blacksmiths++;
                }
            }

            return blacksmiths >= RunRules.MIN_BLACKSMITHS && blacksmiths <= RunRules.MAX_BLACKSMITHS;
        }

        /// <summary>Whether the fewest elites over all paths from floor 1 to the boss is exactly 1 and the most is 3 or 4 (a pass over the floors, not a walk of every path).</summary>
        public static bool ElitesOnPathsInRange(ActMap map)
        {
            (int fewest, int most) = ElitePaths.Count(
                map.FloorCount,
                floor => map.Floor(floor).Count,
                (floor, index) => map.Floor(floor)[index].Type == StopType.Elite,
                (floor, index) => map.Floor(floor)[index].Links.Select(link => link.Index));
            return fewest == RunRules.SAFEST_PATH_ELITES
                && most >= RunRules.MIN_RISKIEST_PATH_ELITES
                && most <= RunRules.MAX_RISKIEST_PATH_ELITES;
        }

        /// <summary>Whether every stop of floor 4 has a path to a merchant on floors 5 to 10.</summary>
        public static bool EveryFloorFourStopReachesMerchant(ActMap map)
        {
            bool[] reaches = null;
            for (int floor = RunRules.MERCHANT_LAST_FLOOR; floor >= RunRules.MERCHANT_REACH_FLOOR; floor--)
            {
                var stops = map.Floor(floor);
                var reachesHere = new bool[stops.Count];
                for (int i = 0; i < stops.Count; i++)
                {
                    bool isMerchant = floor >= RunRules.MERCHANT_FIRST_FLOOR && stops[i].Type == StopType.Merchant;
                    reachesHere[i] = isMerchant || AnyLinkReaches(stops[i], reaches);
                }

                reaches = reachesHere;
            }

            return Array.TrueForAll(reaches, reached => reached);
        }

        public static bool FightShareInRange(ActMap map)
        {
            int fights = 0;
            int stops = 0;
            for (int floor = 1; floor <= RunRules.ACT_FLOORS; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    stops++;
                    if (stop.Type == StopType.Fight)
                    {
                        fights++;
                    }
                }
            }

            return fights * RunRules.PERCENT >= stops * RunRules.MIN_FIGHT_SHARE_PERCENT
                && fights * RunRules.PERCENT <= stops * RunRules.MAX_FIGHT_SHARE_PERCENT;
        }

        private static bool AnyLinkReaches(MapStop stop, bool[] nextFloorReaches)
        {
            if (nextFloorReaches == null)
            {
                return false;
            }

            foreach (StopId link in stop.Links)
            {
                if (nextFloorReaches[link.Index])
                {
                    return true;
                }
            }

            return false;
        }
    }
}
