namespace Autobattler.Simulation
{
    /// <summary>
    /// Asks who each unit would pick as its first target when a fight starts, without playing the fight. It builds the
    /// same starting state a fight does and calls the same <see cref="Targeting"/> the engine calls on its first tick,
    /// so a preview can never disagree with the fight. Only that first pick is told: nothing about what happens next.
    /// </summary>
    public static class FirstTargets
    {
        /// <summary>No unit to target (the other team is empty).</summary>
        public const int NONE = -1;

        /// <summary>
        /// The first target of every unit, as unit ids (team A's placements in order, then team B's, as in a fight):
        /// element i is the id unit i picks, or <see cref="NONE"/> when the other team has no units.
        /// </summary>
        public static int[] Of(TeamSetup teamA, TeamSetup teamB)
        {
            var state = new BattleState(0, teamA, teamB);
            var targets = new int[state.Units.Count];
            for (int i = 0; i < targets.Length; i++)
            {
                BattleUnit target = Targeting.EnsureTarget(state, state.Units[i]);
                targets[i] = target == null ? NONE : target.Id;
            }

            return targets;
        }

        /// <summary>
        /// The unit each unit's move would be cast on from the starting board, as unit ids like <see cref="Of"/>. It asks
        /// the same finders a cast does, except that a move cast on the current target is not held back by range: the
        /// preview shows where a move aims, not when it reaches. <see cref="NONE"/> for a unit with no move to cast, or
        /// with no one to cast it on (a heal before anyone is hurt).
        /// </summary>
        public static int[] MoveTargetsOf(TeamSetup teamA, TeamSetup teamB)
        {
            var state = new BattleState(0, teamA, teamB);
            var targets = new int[state.Units.Count];
            for (int i = 0; i < targets.Length; i++)
            {
                BattleUnit unit = state.Units[i];
                Targeting.EnsureTarget(state, unit);
                BattleUnit target = unit.Ability == null ? null : MoveTarget(state, unit);
                targets[i] = target == null ? NONE : target.Id;
            }

            return targets;
        }

        private static BattleUnit MoveTarget(BattleState state, BattleUnit caster)
        {
            switch (caster.Ability.Targeting)
            {
                case AbilityTargeting.CurrentTarget:
                    return caster.Target;
                case AbilityTargeting.MostHurtAlly:
                    return Targeting.FindMostHurtAlly(state, caster);
                case AbilityTargeting.SelfAndAdjacentAllies:
                case AbilityTargeting.SelfAndRowAllies:
                case AbilityTargeting.SelfAndLaneAllies:
                case AbilityTargeting.Self:
                    return caster;
                case AbilityTargeting.MostHurtBackRowAlly:
                case AbilityTargeting.MostHurtBackRowAndMostHurtAlly:
                    return Targeting.FindMostHurtBackRowAlly(state, caster);
                case AbilityTargeting.EnemyHealer:
                    return Targeting.FindHealerEnemy(state, caster);
                case AbilityTargeting.EnemyAreaCaster:
                    return Targeting.FindAreaCasterEnemy(state, caster);
                case AbilityTargeting.EnemyOwnLane:
                    return Targeting.FindOwnLaneEnemy(state, caster) ?? caster.Target;
                default:
                    return Targeting.FindBacklineEnemy(state, caster);
            }
        }
    }
}
