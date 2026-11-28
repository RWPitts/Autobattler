using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// Watches one team's back row for enemies standing in it, and tells which ones arrived for the first time this fight.
    /// Each watcher (a unit with a back-row trigger or passive) keeps its own.
    /// </summary>
    internal sealed class BackRowWatch
    {
        private readonly HashSet<int> seen = new HashSet<int>();

        /// <summary>True if a living enemy of <paramref name="team"/> stands in that team's back row for the first time.</summary>
        public bool SeeNewArrivals(BattleState state, Team team)
        {
            bool arrived = false;
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.IsAlive && unit.Hp > 0 && unit.Team != team && IsInBackRow(team, unit.Cell))
                {
                    arrived |= seen.Add(unit.Id);
                }
            }

            return arrived;
        }

        /// <summary>True if the cell is the back-most row of <paramref name="team"/>'s half.</summary>
        public static bool IsInBackRow(Team team, Cell cell)
        {
            return BattleGrid.ForwardRank(team, cell) == 0;
        }
    }
}
