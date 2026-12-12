namespace Autobattler.Simulation
{
    /// <summary>
    /// Dominate (Warlock capstone): each time the Warlock's move fires on an enemy, that enemy fights for the Warlock's side for
    /// <see cref="SimulationRules.DOMINATE_TICKS"/> (a boss for <see cref="SimulationRules.DOMINATE_BOSS_TICKS"/>). It lands with the
    /// tick's statuses. While dominated, its side (<see cref="BattleUnit.Team"/>) is the Warlock's, so every ally and enemy rule reads
    /// it that way, but it still counts for its home team (<see cref="BattleUnit.HomeTeam"/>): the fight never ends because a team's
    /// last unit is dominated. It drops its target at the start and at the end, and picks a new one by the normal rules; a charging
    /// Raider's charge ends. Dominated again, the time starts over. Its statuses, shield and buffs stay.
    /// </summary>
    internal static class Dominate
    {
        /// <summary>The caster has just cast on <paramref name="target"/>: a Dominate Warlock's enemy target waits for the tick's statuses.</summary>
        public static void OnCast(BattleUnit caster, BattleUnit target)
        {
            if (caster.HasCapstone(ClassCapstone.Dominate) && target != null && target.Team != caster.Team)
            {
                caster.DominateTarget = target;
            }
        }

        /// <summary>With the tick's statuses: each Dominate cast of the tick puts its target, if still standing, on the Warlock's side.</summary>
        public static void Land(BattleState state)
        {
            if (!state.HasCapstone(ClassCapstone.Dominate))
            {
                return;
            }

            foreach (BattleUnit warlock in state.Units)
            {
                BattleUnit target = warlock.DominateTarget;
                if (target == null)
                {
                    continue;
                }

                warlock.DominateTarget = null;
                if (target.IsAlive && target.Hp > 0 && (target.Team != warlock.Team || target.IsDominated))
                {
                    Take(state, warlock, target);
                }
            }
        }

        /// <summary>At the end of the tick: each living unit whose Dominate runs out fights for its own team again.</summary>
        public static void EndExpired(BattleState state)
        {
            if (!state.HasCapstone(ClassCapstone.Dominate))
            {
                return;
            }

            foreach (BattleUnit unit in state.Units)
            {
                if (unit.IsAlive && unit.IsDominated && unit.DominatedLastTick == state.Tick)
                {
                    GoHome(state, unit);
                }
            }
        }

        /// <summary>A target dominated toward the Warlock's enemies whose home is the Warlock's side simply goes home.</summary>
        private static void Take(BattleState state, BattleUnit warlock, BattleUnit target)
        {
            if (warlock.Team == target.HomeTeam)
            {
                GoHome(state, target);
                return;
            }

            state.Emit(BattleEvent.CapstoneFired(state.Tick, warlock.Id, target.Id, ClassCapstone.Dominate));
            if (target.IsCharging)
            {
                FlankCharge.End(state, target);
            }

            int ticks = target.IsBoss ? SimulationRules.DOMINATE_BOSS_TICKS : SimulationRules.DOMINATE_TICKS;
            target.SwitchSide(warlock.Team, state.Tick + ticks);
            state.Emit(BattleEvent.Dominated(state.Tick, target.Id, warlock.Id, ticks));
        }

        private static void GoHome(BattleState state, BattleUnit unit)
        {
            unit.SwitchSide(unit.HomeTeam, -1);
            state.Emit(BattleEvent.DominateEnded(state.Tick, unit.Id));
        }
    }
}
