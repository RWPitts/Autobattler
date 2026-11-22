namespace Autobattler.Simulation
{
    /// <summary>
    /// Breadth-first search over the 8-direction board. Other units block, and so does one optional cell. The
    /// search expands neighbours in the unit's own neighbour order, so ties between equal paths are decided
    /// relative to its forward direction.
    /// </summary>
    internal sealed class PathFinder
    {
        private const int CELL_COUNT = SimulationRules.COLUMNS * SimulationRules.ROWS;

        private readonly BattleGrid grid;
        private readonly int[] visitedStamps = new int[CELL_COUNT];
        private readonly int[] parents = new int[CELL_COUNT];
        private readonly int[] queue = new int[CELL_COUNT];
        private int stamp;

        public PathFinder(BattleGrid grid)
        {
            this.grid = grid;
        }

        /// <summary>
        /// Finds the nearest free cell within <paramref name="range"/> of the target and returns the first step of the
        /// shortest path there. False if no such cell can be reached.
        /// </summary>
        public bool TryGetFirstStep(Team team, Cell start, Cell target, int range, Cell? blockedCell, out Cell firstStep)
        {
            stamp++;
            int startIndex = BattleGrid.IndexOf(start);
            visitedStamps[startIndex] = stamp;
            queue[0] = startIndex;
            int head = 0;
            int tail = 1;

            while (head < tail)
            {
                int currentIndex = queue[head++];
                Cell current = BattleGrid.CellAt(currentIndex);

                for (int i = 0; i < BattleGrid.NEIGHBOUR_COUNT; i++)
                {
                    if (!BattleGrid.TryGetNeighbour(team, current, i, out Cell next))
                    {
                        continue;
                    }

                    int nextIndex = BattleGrid.IndexOf(next);
                    if (visitedStamps[nextIndex] == stamp || !grid.IsFree(next) || next == blockedCell)
                    {
                        continue;
                    }

                    visitedStamps[nextIndex] = stamp;
                    parents[nextIndex] = currentIndex;

                    if (BattleGrid.Distance(next, target) <= range)
                    {
                        firstStep = BattleGrid.CellAt(FirstStepIndex(nextIndex, startIndex));
                        return true;
                    }

                    queue[tail++] = nextIndex;
                }
            }

            firstStep = default;
            return false;
        }

        private int FirstStepIndex(int goalIndex, int startIndex)
        {
            int index = goalIndex;
            while (parents[index] != startIndex)
            {
                index = parents[index];
            }

            return index;
        }
    }
}
