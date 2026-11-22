using System;

namespace Autobattler.Run
{
    /// <summary>
    /// The map rules that a drawn map can still break: every path meets 2 or 3 elites, every stop of floor 4 can reach a
    /// merchant in floors 5 to 10, and fights are 40 to 60 percent of the stops before the boss. (Floor sizes, links,
    /// fight-only floors and the camp floor hold by construction; the tests check them too.)
    /// </summary>
    internal static class MapChecker
    {
        public static bool IsValid(ActMap map)
        {
            return ElitesPerPathInRange(map) && EveryFloorFourStopReachesMerchant(map) && FightShareInRange(map);
        }

        /// <summary>Whether the fewest and the most elites over all paths from floor 1 to the boss are within 2 to 3 (a pass over the floors, not a walk of every path).</summary>
        public static bool ElitesPerPathInRange(ActMap map)
        {
            int[] fewest = null;
            int[] most = null;
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                var stops = map.Floor(floor);
                var nextFewest = new int[stops.Count];
                var nextMost = new int[stops.Count];
                for (int i = 0; i < stops.Count; i++)
                {
                    nextFewest[i] = floor == 1 ? 0 : int.MaxValue;
                    nextMost[i] = floor == 1 ? 0 : int.MinValue;
                }

                if (floor > 1)
                {
                    var parents = map.Floor(floor - 1);
                    for (int p = 0; p < parents.Count; p++)
                    {
                        foreach (StopId link in parents[p].Links)
                        {
                            nextFewest[link.Index] = Math.Min(nextFewest[link.Index], fewest[p]);
                            nextMost[link.Index] = Math.Max(nextMost[link.Index], most[p]);
                        }
                    }
                }

                for (int i = 0; i < stops.Count; i++)
                {
                    int elite = stops[i].Type == StopType.Elite ? 1 : 0;
                    nextFewest[i] += elite;
                    nextMost[i] += elite;
                }

                fewest = nextFewest;
                most = nextMost;
            }

            return fewest[0] >= RunRules.MIN_ELITES_PER_PATH && most[0] <= RunRules.MAX_ELITES_PER_PATH;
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
