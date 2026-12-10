using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// Picks targets. Every tie ends in forward rank (relative to the unit looking) and then absolute column, so
    /// mirrored setups pick mirrored targets. No target search finds a Stealthed unit (see <see cref="RogueAmbush"/>).
    /// </summary>
    internal static class Targeting
    {
        /// <summary>
        /// Keeps the current target while it lives and isn't Stealthed; otherwise takes the nearest enemy. A Deadeye instead takes the
        /// weakest enemy it can shoot whenever there is one (see <see cref="FindDeadeyeTarget"/>). A taunted unit takes its taunter
        /// before any of that (see <see cref="Challenge"/>).
        /// </summary>
        public static BattleUnit EnsureTarget(BattleState state, BattleUnit unit)
        {
            BattleUnit taunter = Challenge.TaunterOf(state, unit);
            if (taunter != null)
            {
                unit.Target = taunter;
                return taunter;
            }

            if (PassiveFamily.HasDeadeye(unit.Definition.Passive))
            {
                BattleUnit weakest = FindDeadeyeTarget(state, unit);
                if (weakest != null)
                {
                    unit.Target = weakest;
                    return weakest;
                }
            }

            if (unit.Target == null || !IsTargetableEnemy(state, unit, unit.Target))
            {
                unit.Target = FindNearestEnemy(state, unit);
            }

            return unit.Target;
        }

        /// <summary>A living enemy of the unit that may be targeted: not Stealthed.</summary>
        private static bool IsTargetableEnemy(BattleState state, BattleUnit unit, BattleUnit candidate)
        {
            return candidate.IsAlive && candidate.Team != unit.Team && !RogueAmbush.IsHidden(state, candidate);
        }

        /// <summary>The nearest enemy by Chebyshev distance; ties go to the front-most row, then the lowest column.</summary>
        public static BattleUnit FindNearestEnemy(BattleState state, BattleUnit unit)
        {
            BattleUnit best = null;
            int bestDistance = int.MaxValue;

            foreach (BattleUnit candidate in state.Units)
            {
                if (!IsTargetableEnemy(state, unit, candidate))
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
        /// A Deadeye's target. Overwatch: the weakest enemy in range standing in its team's back row. Spotter: the weakest enemy in
        /// its own lane, at any range. Then, and for a plain Deadeye, the weakest enemy in range. Null when there is none.
        /// </summary>
        private static BattleUnit FindDeadeyeTarget(BattleState state, BattleUnit unit)
        {
            UnitPassive passive = unit.Definition.Passive;
            BattleUnit first = null;
            if (PassiveFamily.WatchesBackRow(passive))
            {
                first = FindWeakest(state, unit, WeakestAmong.InRangeInBackRow);
            }
            else if (PassiveFamily.SpotsOwnLane(passive))
            {
                first = FindWeakest(state, unit, WeakestAmong.OwnLane);
            }

            return first ?? FindWeakestInRange(state, unit);
        }

        /// <summary>True when the unit's basic attack reaches the target: within its attack range, or anywhere in its own lane for a Spotter.</summary>
        public static bool CanShoot(BattleUnit unit, BattleUnit target)
        {
            return IsInRange(unit, target) || (PassiveFamily.SpotsOwnLane(unit.Definition.Passive) && target.Cell.Column == unit.Cell.Column);
        }

        /// <summary>
        /// The nearest living enemy of the shooter standing behind the target in the target's lane, seen from the shooter; null when
        /// there is none. A pierce is area damage, not a target: a Stealthed unit can be found.
        /// </summary>
        public static BattleUnit FindBehindInLane(BattleState state, BattleUnit shooter, BattleUnit target)
        {
            int targetRank = BattleGrid.ForwardRank(shooter.Team, target.Cell);
            BattleUnit best = null;
            foreach (BattleUnit candidate in state.Units)
            {
                if (!candidate.IsAlive || candidate.Team == shooter.Team || candidate.Cell.Column != target.Cell.Column
                    || BattleGrid.ForwardRank(shooter.Team, candidate.Cell) <= targetRank)
                {
                    continue;
                }

                if (best == null || BattleGrid.ForwardRank(shooter.Team, candidate.Cell) < BattleGrid.ForwardRank(shooter.Team, best.Cell))
                {
                    best = candidate;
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
            return FindWeakest(state, unit, WeakestAmong.InRange);
        }

        /// <summary>The enemy with the fewest HP anywhere on the board, ties as for <see cref="FindWeakestInRange"/>; null with none.</summary>
        public static BattleUnit FindWeakestEnemy(BattleState state, BattleUnit unit)
        {
            return FindWeakest(state, unit, WeakestAmong.Anywhere);
        }

        private static bool IsInRange(BattleUnit unit, BattleUnit candidate)
        {
            return BattleGrid.Distance(unit.Cell, candidate.Cell) <= unit.AttackRange;
        }

        /// <summary>Which enemies a weakest-enemy search looks at (an enum, not a delegate, so the per-tick search allocates nothing).</summary>
        private enum WeakestAmong
        {
            InRange,
            InRangeInBackRow,
            OwnLane,
            Anywhere
        }

        private static bool Accepts(BattleUnit unit, BattleUnit candidate, WeakestAmong among)
        {
            switch (among)
            {
                case WeakestAmong.InRangeInBackRow:
                    return IsInRange(unit, candidate) && BackRowWatch.IsInBackRow(unit.Team, candidate.Cell);
                case WeakestAmong.OwnLane:
                    return candidate.Cell.Column == unit.Cell.Column;
                case WeakestAmong.Anywhere:
                    return true;
                default:
                    return IsInRange(unit, candidate);
            }
        }

        /// <summary>The living enemy among those searched with the fewest HP; ties go to the front-most row, then the lowest column.</summary>
        private static BattleUnit FindWeakest(BattleState state, BattleUnit unit, WeakestAmong among)
        {
            BattleUnit best = null;

            foreach (BattleUnit candidate in state.Units)
            {
                if (!IsTargetableEnemy(state, unit, candidate) || !Accepts(unit, candidate, among))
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
                if (!IsTargetableEnemy(state, unit, candidate))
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

        /// <summary>The enemy healer (its ability heals or shields), the back-most first, then the lowest column; with none, the backline enemy.</summary>
        public static BattleUnit FindHealerEnemy(BattleState state, BattleUnit unit)
        {
            return FindEnemyWhoseMove(state, unit, IsHealer);
        }

        /// <summary>The enemy whose ability hits an area (a lane, a row or a radius), the back-most first, then the lowest column; with none, the backline enemy.</summary>
        public static BattleUnit FindAreaCasterEnemy(BattleState state, BattleUnit unit)
        {
            return FindEnemyWhoseMove(state, unit, IsAreaCaster);
        }

        /// <summary>The enemy whose move passes the check, the back-most first, then the lowest column; with none, the backline enemy.</summary>
        private static BattleUnit FindEnemyWhoseMove(BattleState state, BattleUnit unit, Func<BattleUnit, bool> moveCheck)
        {
            BattleUnit best = null;

            foreach (BattleUnit candidate in state.Units)
            {
                if (!IsTargetableEnemy(state, unit, candidate) || !moveCheck(candidate))
                {
                    continue;
                }

                if (best == null || IsNearerFarEnd(unit.Team, candidate, best))
                {
                    best = candidate;
                }
            }

            return best ?? FindBacklineEnemy(state, unit);
        }

        /// <summary>The nearest living enemy in the unit's own lane, at any distance, then the first in unit order; null when the lane has none.</summary>
        public static BattleUnit FindOwnLaneEnemy(BattleState state, BattleUnit unit)
        {
            BattleUnit best = null;

            foreach (BattleUnit candidate in state.Units)
            {
                if (!IsTargetableEnemy(state, unit, candidate) || candidate.Cell.Column != unit.Cell.Column)
                {
                    continue;
                }

                if (best == null || BattleGrid.Distance(unit.Cell, candidate.Cell) < BattleGrid.Distance(unit.Cell, best.Cell))
                {
                    best = candidate;
                }
            }

            return best;
        }

        private static bool IsAreaCaster(BattleUnit unit)
        {
            if (unit.Ability == null)
            {
                return false;
            }

            foreach (AbilityEffect effect in unit.Ability.Effects)
            {
                if (AbilityDefinition.HitsArea(effect))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsHealer(BattleUnit unit)
        {
            if (unit.Ability == null)
            {
                return false;
            }

            foreach (AbilityEffect effect in unit.Ability.Effects)
            {
                if (effect.Kind == AbilityEffectKind.Heal || effect.Kind == AbilityEffectKind.Shield)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The living ally (the unit itself included) with the lowest HP fraction that is missing HP. Fractions are
        /// compared by cross-multiplying. Equal fractions go to the front-most ally, then the lowest column.
        /// </summary>
        public static BattleUnit FindMostHurtAlly(BattleState state, BattleUnit unit)
        {
            return FindMostHurtAlly(state, unit, false);
        }

        /// <summary>The most-hurt living ally other than <paramref name="besides"/>, chosen as <see cref="FindMostHurtAlly(BattleState, BattleUnit)"/> does.</summary>
        public static BattleUnit FindMostHurtAllyBesides(BattleState state, BattleUnit unit, BattleUnit besides)
        {
            return FindMostHurtAlly(state, unit, false, besides);
        }

        /// <summary>The most-hurt ally standing in the unit's team's back row; with none hurt there, the most-hurt ally anywhere.</summary>
        public static BattleUnit FindMostHurtBackRowAlly(BattleState state, BattleUnit unit)
        {
            return FindMostHurtAlly(state, unit, true) ?? FindMostHurtAlly(state, unit, false);
        }

        private static BattleUnit FindMostHurtAlly(BattleState state, BattleUnit unit, bool backRowOnly, BattleUnit besides = null)
        {
            BattleUnit best = null;

            foreach (BattleUnit candidate in state.Units)
            {
                if (!candidate.IsAlive || candidate.Hp <= 0 || candidate == besides || candidate.Team != unit.Team || candidate.Hp >= candidate.MaxHp
                    || (backRowOnly && !BackRowWatch.IsInBackRow(unit.Team, candidate.Cell)))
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
