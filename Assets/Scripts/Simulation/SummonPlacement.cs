namespace Autobattler.Simulation
{
    /// <summary>Where a summoned unit grows: the empty cell in front of its summoner, or the nearest empty cell on the summoner's side.</summary>
    internal static class SummonPlacement
    {
        /// <summary>
        /// The empty cell directly in front of the summoner (one row toward the enemy). When that cell is taken or off the summoner's
        /// half of the board, the empty cell of the summoner's half nearest to it by Chebyshev distance; ties go to the cell nearer the
        /// enemy, then the lowest column, so a mirrored setup grows a mirrored treant. False when the half has no empty cell.
        /// </summary>
        public static bool TryFindCell(BattleGrid grid, BattleUnit summoner, out Cell cell)
        {
            int forward = summoner.HomeTeam == Team.TeamA ? 1 : -1;
            var front = new Cell(summoner.Cell.Column, summoner.Cell.Row + forward);

            cell = default;
            bool found = false;
            int bestDistance = 0;
            for (int row = 0; row < SimulationRules.ROWS; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    var candidate = new Cell(column, row);
                    if (!BattleGrid.IsInTeamHalf(summoner.HomeTeam, candidate) || !grid.IsFree(candidate))
                    {
                        continue;
                    }

                    int distance = BattleGrid.Distance(front, candidate);
                    if (!found || distance < bestDistance || (distance == bestDistance && IsBetterTie(summoner.HomeTeam, candidate, cell)))
                    {
                        cell = candidate;
                        bestDistance = distance;
                        found = true;
                    }
                }
            }

            return found;
        }

        private static bool IsBetterTie(Team team, Cell candidate, Cell best)
        {
            int candidateRank = BattleGrid.ForwardRank(team, candidate);
            int bestRank = BattleGrid.ForwardRank(team, best);
            return candidateRank != bestRank ? candidateRank > bestRank : candidate.Column < best.Column;
        }
    }
}
