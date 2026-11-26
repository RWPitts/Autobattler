using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Links the stops of each floor to the next. A floor's links form one staircase from its first stop and the next
    /// floor's first stop to the two last ones, so no links cross, every stop of the next floor has a link in, and every
    /// stop has a link out (at most 2). Together that makes every stop reachable from floor 1 and leading to the boss.
    /// A link only joins stops at about the same height (<see cref="IsWithinOneRow"/>); every pair of floor sizes still
    /// has a staircase inside that limit.
    /// </summary>
    internal static class MapLinker
    {
        private const int MOVE_COUNT = 3;

        public static void LinkAll(MapBlueprint map, SeededRandom random)
        {
            for (int floor = 1; floor < map.FloorCount; floor++)
            {
                StopDraft[] from = map.Floor(floor);
                int toSize = map.Floor(floor + 1).Length;
                from[0].Links.Add(0);
                if (!Extend(from, toSize, 0, 0, random))
                {
                    // Every pair of floor sizes (3 or 4 stops, or the single boss stop) has a staircase, so this cannot happen.
                    throw new InvalidOperationException("No staircase of links fits floor " + floor + ".");
                }
            }
        }

        /// <summary>
        /// Steps from the link just made (stop <paramref name="row"/> to stop <paramref name="column"/> of the next
        /// floor) to the last pair: next stop, next target, or both, tried in random order, undoing a step that leads nowhere.
        /// </summary>
        private static bool Extend(StopDraft[] from, int toSize, int row, int column, SeededRandom random)
        {
            if (row == from.Length - 1 && column == toSize - 1)
            {
                return true;
            }

            int[] moves = ShuffledMoves(random);
            foreach (int move in moves)
            {
                bool nextStop = move != 1;
                bool nextTarget = move != 0;
                int nextRow = nextStop ? row + 1 : row;
                int nextColumn = nextTarget ? column + 1 : column;
                bool fits = nextRow < from.Length && nextColumn < toSize
                    && (nextStop || from[row].Links.Count < RunRules.MAX_LINKS_PER_STOP)
                    && IsWithinOneRow(nextRow, from.Length, nextColumn, toSize);
                if (!fits)
                {
                    continue;
                }

                from[nextRow].Links.Add(nextColumn);
                if (Extend(from, toSize, nextRow, nextColumn, random))
                {
                    return true;
                }

                from[nextRow].Links.RemoveAt(from[nextRow].Links.Count - 1);
            }

            return false;
        }

        /// <summary>
        /// Whether a link from stop <paramref name="fromIndex"/> of a floor of <paramref name="fromSize"/> stops to stop
        /// <paramref name="toIndex"/> of the next floor climbs or drops at most <see cref="RunRules.LINK_SHIFT_PARTS"/>'s
        /// part of the floor's height. A stop's place is (index + 0.5) / size, compared in whole numbers so a link of
        /// exactly that part is never lost to rounding. Any link into the boss, the next floor's only stop, is allowed.
        /// </summary>
        internal static bool IsWithinOneRow(int fromIndex, int fromSize, int toIndex, int toSize)
        {
            if (toSize == 1)
            {
                return true;
            }

            int shift = Math.Abs((2 * fromIndex + 1) * toSize - (2 * toIndex + 1) * fromSize);
            return shift * RunRules.LINK_SHIFT_PARTS <= 2 * fromSize * toSize;
        }

        /// <summary>The three moves (0 next stop, 1 next target, 2 both) in a random order.</summary>
        private static int[] ShuffledMoves(SeededRandom random)
        {
            int[] moves = { 0, 1, 2 };
            for (int i = MOVE_COUNT - 1; i > 0; i--)
            {
                int j = random.NextInt(i + 1);
                (moves[i], moves[j]) = (moves[j], moves[i]);
            }

            return moves;
        }
    }
}
