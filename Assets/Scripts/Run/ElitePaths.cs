using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// Counts the elites on the paths from floor 1 to the boss with one pass over the floors (not a walk of every path):
    /// for each stop, the fewest and the most elites on any path that ends there. It reads a map through functions, so
    /// the finished <see cref="ActMap"/> and a <see cref="MapBlueprint"/> still being drawn use the same count.
    /// </summary>
    internal static class ElitePaths
    {
        /// <returns>The fewest and the most elites over all paths from floor 1 to the boss (the last floor has one stop).</returns>
        public static (int Fewest, int Most) Count(
            int floorCount,
            Func<int, int> stopsOn,
            Func<int, int, bool> isElite,
            Func<int, int, IEnumerable<int>> linksOf)
        {
            int[] fewest = null;
            int[] most = null;
            for (int floor = 1; floor <= floorCount; floor++)
            {
                int size = stopsOn(floor);
                var nextFewest = new int[size];
                var nextMost = new int[size];
                if (floor > 1)
                {
                    Array.Fill(nextFewest, int.MaxValue);
                    Array.Fill(nextMost, int.MinValue);
                    for (int parent = 0; parent < fewest.Length; parent++)
                    {
                        foreach (int child in linksOf(floor - 1, parent))
                        {
                            nextFewest[child] = Math.Min(nextFewest[child], fewest[parent]);
                            nextMost[child] = Math.Max(nextMost[child], most[parent]);
                        }
                    }
                }

                for (int i = 0; i < size; i++)
                {
                    int elite = isElite(floor, i) ? 1 : 0;
                    nextFewest[i] += elite;
                    nextMost[i] += elite;
                }

                fewest = nextFewest;
                most = nextMost;
            }

            return (fewest[0], most[0]);
        }
    }
}
