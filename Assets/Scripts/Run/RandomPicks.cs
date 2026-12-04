using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Random draws that differ while the source has enough items.</summary>
    internal static class RandomPicks
    {
        /// <summary>
        /// Draws <paramref name="count"/> items: each is taken out of a pool, which is refilled with the whole source when it
        /// runs dry, so items repeat only when the source has too few. Empty (and no random number used) when the source is.
        /// </summary>
        public static List<T> Draw<T>(IReadOnlyList<T> source, int count, SeededRandom random)
        {
            var picks = new List<T>();
            if (source.Count == 0)
            {
                return picks;
            }

            var pool = new List<T>();
            for (int i = 0; i < count; i++)
            {
                if (pool.Count == 0)
                {
                    pool.AddRange(source);
                }

                int pick = random.NextInt(pool.Count);
                picks.Add(pool[pick]);
                pool.RemoveAt(pick);
            }

            return picks;
        }

        /// <summary>Puts the items in a random order.</summary>
        public static void Shuffle<T>(List<T> items, SeededRandom random)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int swap = random.NextInt(i + 1);
                (items[i], items[swap]) = (items[swap], items[i]);
            }
        }
    }
}
