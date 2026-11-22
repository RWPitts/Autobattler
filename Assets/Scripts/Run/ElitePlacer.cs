using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Puts elites on single stops of floors 4 to 12 so that the player chooses how many to meet: the safest path from
    /// floor 1 to the boss meets exactly 1 and the riskiest meets 3 or 4. No floor becomes all elites.
    /// First elites are added, each on a random stop of a path that has none yet, until every path has one (the last one
    /// added is on a path with none, so the safest path ends with exactly 1). Then more are added on random stops while the
    /// riskiest path has fewer than its target (3 or 4), keeping any addition that leaves the safest path at 1 and the
    /// riskiest at no more than 4. A draw that gets stuck is left for <see cref="MapChecker"/> to refuse.
    /// </summary>
    internal static class ElitePlacer
    {
        public static void Place(MapBlueprint map, SeededRandom random)
        {
            CoverEveryPath(map, random);
            RaiseRiskiestPath(map, random);
        }

        private static void CoverEveryPath(MapBlueprint map, SeededRandom random)
        {
            List<StopDraft> candidates = StopsOnPathsWithoutElites(map);
            while (candidates.Count > 0)
            {
                candidates[random.NextInt(candidates.Count)].Type = StopType.Elite;
                candidates = StopsOnPathsWithoutElites(map);
            }
        }

        private static void RaiseRiskiestPath(MapBlueprint map, SeededRandom random)
        {
            int target = RunRules.MIN_RISKIEST_PATH_ELITES + random.NextInt(RunRules.MAX_RISKIEST_PATH_ELITES - RunRules.MIN_RISKIEST_PATH_ELITES + 1);
            for (int attempt = 0; attempt < RunRules.ELITE_RAISE_TRIES; attempt++)
            {
                if (CountPaths(map).Most >= target)
                {
                    return;
                }

                int floor = RunRules.ELITE_FIRST_FLOOR + random.NextInt(RunRules.ELITE_LAST_FLOOR - RunRules.ELITE_FIRST_FLOOR + 1);
                StopDraft[] stops = map.Floor(floor);
                StopDraft stop = stops[random.NextInt(stops.Length)];
                if (stop.Type == StopType.Elite || IsLastNonElite(stops))
                {
                    continue;
                }

                stop.Type = StopType.Elite;
                (int fewest, int most) = CountPaths(map);
                if (fewest != RunRules.SAFEST_PATH_ELITES || most > RunRules.MAX_RISKIEST_PATH_ELITES)
                {
                    stop.Type = null;
                }
            }
        }

        /// <summary>
        /// The stops of floors 4 to 12 that lie on a path from floor 1 to the boss with no elite on it, and could become an
        /// elite without making their floor all elites.
        /// </summary>
        private static List<StopDraft> StopsOnPathsWithoutElites(MapBlueprint map)
        {
            var reachable = new bool[map.FloorCount][];
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                StopDraft[] stops = map.Floor(floor);
                reachable[floor - 1] = new bool[stops.Length];
                for (int i = 0; i < stops.Length; i++)
                {
                    reachable[floor - 1][i] = stops[i].Type != StopType.Elite && (floor == 1 || ReachedFromPrevious(map, reachable, floor, i));
                }
            }

            var leading = new bool[map.FloorCount][];
            var candidates = new List<StopDraft>();
            for (int floor = map.FloorCount; floor >= 1; floor--)
            {
                StopDraft[] stops = map.Floor(floor);
                leading[floor - 1] = new bool[stops.Length];
                for (int i = 0; i < stops.Length; i++)
                {
                    bool leadsOn = floor == map.FloorCount || stops[i].Links.Exists(link => leading[floor][link]);
                    leading[floor - 1][i] = stops[i].Type != StopType.Elite && leadsOn;
                    if (leading[floor - 1][i] && reachable[floor - 1][i] && IsPlaceable(stops, floor))
                    {
                        candidates.Add(stops[i]);
                    }
                }
            }

            return candidates;
        }

        private static bool ReachedFromPrevious(MapBlueprint map, bool[][] reachable, int floor, int index)
        {
            StopDraft[] parents = map.Floor(floor - 1);
            for (int p = 0; p < parents.Length; p++)
            {
                if (reachable[floor - 2][p] && parents[p].Links.Contains(index))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsPlaceable(StopDraft[] floorStops, int floor)
        {
            return floor >= RunRules.ELITE_FIRST_FLOOR && floor <= RunRules.ELITE_LAST_FLOOR && !IsLastNonElite(floorStops);
        }

        /// <summary>Whether at most one stop of the floor is not an elite yet (making it one would make a whole floor of elites).</summary>
        private static bool IsLastNonElite(StopDraft[] floorStops)
        {
            int open = 0;
            foreach (StopDraft stop in floorStops)
            {
                open += stop.Type == StopType.Elite ? 0 : 1;
            }

            return open <= 1;
        }

        private static (int Fewest, int Most) CountPaths(MapBlueprint map)
        {
            return ElitePaths.Count(
                map.FloorCount,
                floor => map.Floor(floor).Length,
                (floor, index) => map.Floor(floor)[index].Type == StopType.Elite,
                (floor, index) => map.Floor(floor)[index].Links);
        }
    }
}
