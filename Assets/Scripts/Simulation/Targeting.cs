namespace Autobattler.Simulation
{
    /// <summary>
    /// Picks targets. Every tie ends in forward rank (relative to the unit looking) and then absolute column, so
    /// mirrored setups pick mirrored targets.
    /// </summary>
    internal static class Targeting
    {
        /// <summary>
        /// Keeps the current target while it lives; otherwise takes the nearest enemy. A Deadeye instead takes the weakest
        /// enemy in range whenever there is one.
        /// </summary>
        public static BattleUnit EnsureTarget(BattleState state, BattleUnit unit)
        {
            if (unit.Definition.Passive == UnitPassive.Deadeye)
            {
                BattleUnit weakest = FindWeakestInRange(state, unit);
                if (weakest != null)
                {
                    unit.Target = weakest;
                    return weakest;
                }
            }

            if (unit.Target == null || !unit.Target.IsAlive)
            {
                unit.Target = FindNearestEnemy(state, unit);
            }

            return unit.Target;
        }

        /// <summary>The nearest enemy by Chebyshev distance; ties go to the front-most row, then the lowest column.</summary>
        public static BattleUnit FindNearestEnemy(BattleState state, BattleUnit unit)
        {
            BattleUnit best = null;
            int bestDistance = int.MaxValue;

            foreach (BattleUnit candidate in state.Units)
            {
                if (!candidate.IsAlive || candidate.Team == unit.Team)
                {
                    continue;
                }

                int distance = BattleGrid.Distance(unit.Cell, candidate.Cell);
                if (best == null || distance < bestDistance
                    || (distance == bestDistance && IsNearerHome(unit.Team, candidate, best)))
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>
        /// The enemy within the unit's attack range with the fewest HP (the number, not the fraction); ties go to the
        /// front-most row, then the lowest column. Null when no enemy is in range.
        /// </summary>
        public static BattleUnit FindWeakestInRange(BattleState state, BattleUnit unit)
        {
            BattleUnit best = null;

            foreach (BattleUnit candidate in state.Units)
            {
                if (!candidate.IsAlive || candidate.Team == unit.Team
                    || BattleGrid.Distance(unit.Cell, candidate.Cell) > unit.Definition.AttackRange)
                {
                    continue;
                }

                if (best == null || candidate.Hp < best.Hp || (candidate.Hp == best.Hp && IsNearerHome(unit.Team, candidate, best)))
                {
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>The enemy in the back-most row; ties go to the lowest column.</summary>
        public static BattleUnit FindBacklineEnemy(BattleState state, BattleUnit unit)
        {
            BattleUnit best = null;

            foreach (BattleUnit candidate in state.Units)
            {
                if (!candidate.IsAlive || candidate.Team == unit.Team)
                {
                    continue;
                }

                if (best == null || IsNearerFarEnd(unit.Team, candidate, best))
                {
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>
        /// The living ally (the unit itself included) with the lowest HP fraction that is missing HP. Fractions are
        /// compared by cross-multiplying. Equal fractions go to the front-most ally, then the lowest column.
        /// </summary>
        public static BattleUnit FindMostHurtAlly(BattleState state, BattleUnit unit)
        {
            BattleUnit best = null;

            foreach (BattleUnit candidate in state.Units)
            {
                if (!candidate.IsAlive || candidate.Team != unit.Team || candidate.Hp >= candidate.MaxHp)
                {
                    continue;
                }

                if (best == null)
                {
                    best = candidate;
                    continue;
                }

                long candidateScore = (long)candidate.Hp * best.MaxHp;
                long bestScore = (long)best.Hp * candidate.MaxHp;
                if (candidateScore < bestScore || (candidateScore == bestScore && IsNearerFarEnd(unit.Team, candidate, best)))
                {
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>True if a is nearer the viewer's home side than b: a lower forward rank, or the same row and a lower column.</summary>
        private static bool IsNearerHome(Team viewer, BattleUnit a, BattleUnit b)
        {
            int rankA = BattleGrid.ForwardRank(viewer, a.Cell);
            int rankB = BattleGrid.ForwardRank(viewer, b.Cell);
            return rankA != rankB ? rankA < rankB : a.Cell.Column < b.Cell.Column;
        }

        /// <summary>True if a is nearer the far end than b: a higher forward rank, or the same row and a lower column.</summary>
        private static bool IsNearerFarEnd(Team viewer, BattleUnit a, BattleUnit b)
        {
            int rankA = BattleGrid.ForwardRank(viewer, a.Cell);
            int rankB = BattleGrid.ForwardRank(viewer, b.Cell);
            return rankA != rankB ? rankA > rankB : a.Cell.Column < b.Cell.Column;
        }
    }
}
