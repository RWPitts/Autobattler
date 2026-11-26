using System;
using System.Collections.Generic;

namespace Autobattler.Run.Tests
{
    /// <summary>
    /// Checks a map against the rules in the plainest way, by walking every path (the generator checks with a pass over
    /// the floors instead). Each method lists the problems of one rule; <see cref="Problems"/> lists all of them. It
    /// needs no test framework, so a console program can use it too.
    /// </summary>
    internal static class MapProbe
    {
        public static List<string> Problems(ActMap map)
        {
            var problems = FloorSizeProblems(map);
            if (problems.Count > 0)
            {
                return problems;
            }

            problems.AddRange(LinkProblems(map));
            if (problems.Count > 0)
            {
                return problems;
            }

            problems.AddRange(ReachabilityProblems(map));
            problems.AddRange(FightOnlyFloorProblems(map));
            problems.AddRange(EliteFloorProblems(map));
            problems.AddRange(ElitePathProblems(map));
            problems.AddRange(MerchantProblems(map));
            problems.AddRange(CampFloorProblems(map));
            problems.AddRange(FightShareProblems(map));
            problems.AddRange(ContentProblems(map));
            return problems;
        }

        /// <summary>How many different paths lead from floor 1 to the boss.</summary>
        public static int PathCount(ActMap map)
        {
            int paths = 0;
            foreach (MapStop start in map.Floor(1))
            {
                paths += Walk(map, start, stop => 0, (total, _) => total + 1, 0).Count;
            }

            return paths;
        }

        /// <summary>The fewest and the most elites on any path from floor 1 to the boss.</summary>
        public static (int Fewest, int Most) ElitesOnPaths(ActMap map)
        {
            int fewest = int.MaxValue;
            int most = int.MinValue;
            foreach (MapStop start in map.Floor(1))
            {
                foreach (int elites in Walk(map, start, stop => stop.Type == StopType.Elite ? 1 : 0, (total, step) => total + step, 0))
                {
                    fewest = Math.Min(fewest, elites);
                    most = Math.Max(most, elites);
                }
            }

            return (fewest, most);
        }

        /// <summary>13 floors of 3 or 4 stops, then a boss floor with one stop; every stop knows its own position.</summary>
        public static List<string> FloorSizeProblems(ActMap map)
        {
            var problems = new List<string>();
            if (map.FloorCount != RunRules.BOSS_FLOOR)
            {
                problems.Add("floor count " + map.FloorCount);
                return problems;
            }

            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                int size = map.Floor(floor).Count;
                bool sizeOk = floor == RunRules.BOSS_FLOOR ? size == 1 : size >= 3 && size <= 4;
                if (!sizeOk)
                {
                    problems.Add("floor " + floor + " has " + size + " stops");
                    continue;
                }

                for (int i = 0; i < size; i++)
                {
                    if (map.Floor(floor)[i].Id != new StopId(floor, i))
                    {
                        problems.Add("stop id " + map.Floor(floor)[i].Id + " is not at floor " + floor + " position " + i);
                    }
                }
            }

            return problems;
        }

        /// <summary>Every stop links to 1 or 2 different stops of the next floor; the boss links to none.</summary>
        public static List<string> LinkProblems(ActMap map)
        {
            var problems = new List<string>();
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    if (floor == RunRules.BOSS_FLOOR)
                    {
                        if (stop.Links.Count != 0)
                        {
                            problems.Add("the boss links onwards");
                        }

                        continue;
                    }

                    if (stop.Links.Count < 1 || stop.Links.Count > 2)
                    {
                        problems.Add(stop.Id + " has " + stop.Links.Count + " links");
                    }

                    var seen = new HashSet<StopId>();
                    foreach (StopId link in stop.Links)
                    {
                        bool nextFloor = link.Floor == floor + 1 && map.Contains(link);
                        if (!nextFloor || !seen.Add(link))
                        {
                            problems.Add(stop.Id + " has a bad or repeated link to " + link);
                        }
                    }
                }
            }

            return problems;
        }

        /// <summary>
        /// No link climbs or drops more than a third of the floor's height, one row of a 3-stop floor (a stop's place on its
        /// floor is (index + 0.5) / stops). Links into the boss are left out.
        /// </summary>
        public static List<string> LinkShiftProblems(ActMap map)
        {
            const double MAX_SHIFT = 1.0 / 3.0;
            const double ROUNDING = 1e-9;
            var problems = new List<string>();
            for (int floor = 1; floor < RunRules.ACT_FLOORS; floor++)
            {
                int size = map.Floor(floor).Count;
                int nextSize = map.Floor(floor + 1).Count;
                foreach (MapStop stop in map.Floor(floor))
                {
                    foreach (StopId link in stop.Links)
                    {
                        double shift = Math.Abs((stop.Id.Index + 0.5) / size - (link.Index + 0.5) / nextSize);
                        if (shift > MAX_SHIFT + ROUNDING)
                        {
                            problems.Add(stop.Id + " of " + size + " links to " + link + " of " + nextSize + ", a shift of " + shift.ToString("0.000"));
                        }
                    }
                }
            }

            return problems;
        }

        /// <summary>Every stop can be reached from floor 1, and every stop leads to the boss.</summary>
        public static List<string> ReachabilityProblems(ActMap map)
        {
            var problems = new List<string>();
            var forward = new HashSet<StopId>();
            foreach (MapStop start in map.Floor(1))
            {
                MarkForward(map, start, forward);
            }

            var back = new HashSet<StopId> { map.Boss.Id };
            for (int floor = map.FloorCount - 1; floor >= 1; floor--)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    foreach (StopId link in stop.Links)
                    {
                        if (back.Contains(link))
                        {
                            back.Add(stop.Id);
                        }
                    }
                }
            }

            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    if (!forward.Contains(stop.Id))
                    {
                        problems.Add(stop.Id + " cannot be reached from floor 1");
                    }

                    if (!back.Contains(stop.Id))
                    {
                        problems.Add(stop.Id + " does not lead to the boss");
                    }
                }
            }

            return problems;
        }

        /// <summary>Floors 1 to 3 hold fights only.</summary>
        public static List<string> FightOnlyFloorProblems(ActMap map)
        {
            var problems = new List<string>();
            for (int floor = 1; floor <= RunRules.FIGHT_ONLY_FLOORS; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    if (stop.Type != StopType.Fight)
                    {
                        problems.Add(stop.Id + " is a " + stop.Type);
                    }
                }
            }

            return problems;
        }

        /// <summary>Elites only on floors 4 to 12 and never on every stop of a floor, and the boss is the boss floor's only stop.</summary>
        public static List<string> EliteFloorProblems(ActMap map)
        {
            var problems = new List<string>();
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                int elites = 0;
                foreach (MapStop stop in map.Floor(floor))
                {
                    bool eliteAllowed = floor >= RunRules.ELITE_FIRST_FLOOR && floor <= RunRules.ELITE_LAST_FLOOR;
                    bool bossOk = (stop.Type == StopType.Boss) == (floor == RunRules.BOSS_FLOOR);
                    elites += stop.Type == StopType.Elite ? 1 : 0;
                    if ((stop.Type == StopType.Elite && !eliteAllowed) || !bossOk)
                    {
                        problems.Add(stop.Id + " is a " + stop.Type);
                    }
                }

                if (elites == map.Floor(floor).Count)
                {
                    problems.Add("floor " + floor + " is all elites");
                }
            }

            return problems;
        }

        /// <summary>The safest path from floor 1 to the boss meets exactly 1 elite and the riskiest 3 or 4.</summary>
        public static List<string> ElitePathProblems(ActMap map)
        {
            var problems = new List<string>();
            (int fewest, int most) = ElitesOnPaths(map);
            if (fewest != 1 || most < 3 || most > 4)
            {
                problems.Add("paths hold " + fewest + " to " + most + " elites");
            }

            return problems;
        }

        /// <summary>No merchant before floor 5, and every stop of floor 4 can reach a merchant in floors 5 to 10.</summary>
        public static List<string> MerchantProblems(ActMap map)
        {
            var problems = new List<string>();
            for (int floor = 1; floor < RunRules.MERCHANT_FIRST_FLOOR; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    if (stop.Type == StopType.Merchant)
                    {
                        problems.Add(stop.Id + " is a merchant before floor " + RunRules.MERCHANT_FIRST_FLOOR);
                    }
                }
            }

            foreach (MapStop start in map.Floor(RunRules.MERCHANT_REACH_FLOOR))
            {
                if (!FindMerchant(map, start))
                {
                    problems.Add(start.Id + " cannot reach a merchant");
                }
            }

            return problems;
        }

        /// <summary>Every stop of floor 13 is a camp.</summary>
        public static List<string> CampFloorProblems(ActMap map)
        {
            var problems = new List<string>();
            foreach (MapStop stop in map.Floor(RunRules.CAMP_FLOOR))
            {
                if (stop.Type != StopType.Camp)
                {
                    problems.Add(stop.Id + " is a " + stop.Type);
                }
            }

            return problems;
        }

        /// <summary>Normal fights are 40 to 60 percent of the stops before the boss.</summary>
        public static List<string> FightShareProblems(ActMap map)
        {
            var problems = new List<string>();
            int fights = 0;
            int stops = 0;
            for (int floor = 1; floor < RunRules.BOSS_FLOOR; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    stops++;
                    fights += stop.Type == StopType.Fight ? 1 : 0;
                }
            }

            if (fights * 100 < stops * 40 || fights * 100 > stops * 60)
            {
                problems.Add(fights + " fights in " + stops + " stops");
            }

            return problems;
        }

        /// <summary>Fight, elite and boss stops have an enemy group, event stops an event, and no other stop has either.</summary>
        public static List<string> ContentProblems(ActMap map)
        {
            var problems = new List<string>();
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    bool groupOk = stop.HasEnemy == (stop.GroupId != null);
                    bool eventOk = (stop.Type == StopType.Event) == (stop.EventId != null);
                    if (!groupOk || !eventOk)
                    {
                        problems.Add(stop.Id + " has the wrong group or event");
                    }
                }
            }

            return problems;
        }

        private static void MarkForward(ActMap map, MapStop stop, HashSet<StopId> marked)
        {
            if (!marked.Add(stop.Id))
            {
                return;
            }

            foreach (StopId link in stop.Links)
            {
                MarkForward(map, map.Stop(link), marked);
            }
        }

        private static bool FindMerchant(ActMap map, MapStop stop)
        {
            if (stop.Id.Floor >= RunRules.MERCHANT_FIRST_FLOOR && stop.Type == StopType.Merchant)
            {
                return true;
            }

            if (stop.Id.Floor >= RunRules.MERCHANT_LAST_FLOOR)
            {
                return false;
            }

            foreach (StopId link in stop.Links)
            {
                if (FindMerchant(map, map.Stop(link)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Walks every path from a stop to the boss, adding up a value per stop along the way, and returns the total of
        /// each path.
        /// </summary>
        private static List<int> Walk(ActMap map, MapStop stop, Func<MapStop, int> valueOf, Func<int, int, int> add, int soFar)
        {
            int total = add(soFar, valueOf(stop));
            if (stop.Links.Count == 0)
            {
                return new List<int> { total };
            }

            var totals = new List<int>();
            foreach (StopId link in stop.Links)
            {
                totals.AddRange(Walk(map, map.Stop(link), valueOf, add, total));
            }

            return totals;
        }
    }
}
