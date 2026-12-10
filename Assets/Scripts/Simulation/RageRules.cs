namespace Autobattler.Simulation
{
    /// <summary>
    /// When a rage starts or ends. A Rage unit rages below half HP (see <see cref="BattleUnit.IsEnraged"/>); when a War Cry's own
    /// rage starts, every ally next to it rages too for as long as it does; a Blood Bond also rages for a while when an ally next
    /// to it falls; a Reckless Leap leaps next to the lowest-HP enemy when its rage starts.
    /// </summary>
    internal static class RageRules
    {
        /// <summary>Calls each War Cry whose own rage just started, then reports every unit whose rage began or ended since the last report.</summary>
        public static void Announce(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                bool ownRage = unit.HasOwnRage;
                if (ownRage && !unit.OwnRageSeen && PassiveFamily.CallsWarCry(unit.Definition.Passive))
                {
                    CallWarCry(state, unit);
                }

                unit.OwnRageSeen = ownRage;
            }

            foreach (BattleUnit unit in state.Units)
            {
                if (!unit.IsAlive || unit.Hp <= 0 || unit.IsEnraged == unit.RageAnnounced)
                {
                    continue;
                }

                unit.RageAnnounced = unit.IsEnraged;
                state.Emit(unit.RageAnnounced ? BattleEvent.RageStarted(state.Tick, unit.Id) : BattleEvent.RageEnded(state.Tick, unit.Id));
                if (unit.RageAnnounced && unit.Definition.Passive == UnitPassive.RecklessLeap)
                {
                    Leap(state, unit);
                }
            }
        }

        /// <summary>
        /// A Reckless Leap whose rage just started leaps into the empty cell next to the lowest-HP enemy nearest to itself and goes
        /// for that enemy. With no free cell there, or while it can't move (stunned, frozen, rooted or charging), it stays.
        /// </summary>
        private static void Leap(BattleState state, BattleUnit unit)
        {
            BattleUnit prey = Targeting.FindWeakestEnemy(state, unit);
            if (prey == null || !unit.Status.CanMove(state.Tick) || unit.IsCharging)
            {
                return;
            }

            if (BattleGrid.Distance(unit.Cell, prey.Cell) > 1)
            {
                Cell? landing = state.Grid.FreeCellNextTo(prey.Cell, unit.Cell);
                if (landing == null)
                {
                    return;
                }

                Cell from = unit.Cell;
                state.Grid.Move(unit, landing.Value);
                state.Emit(BattleEvent.Moved(state.Tick, unit.Id, from, landing.Value));
            }

            unit.Target = prey;
        }

        /// <summary>A unit has just fallen: every living Blood Bond next to it on its team rages for a while.</summary>
        public static void CheckFallen(BattleState state, BattleUnit fallen)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit != fallen && unit.Team == fallen.Team && unit.IsAlive && unit.Hp > 0 && unit.Definition.Passive == UnitPassive.BloodBond
                    && BattleGrid.Distance(unit.Cell, fallen.Cell) <= 1)
                {
                    unit.TimedRageTicks = SimulationRules.BLOOD_BOND_RAGE_TICKS;
                }
            }
        }

        private static void CallWarCry(BattleState state, BattleUnit caller)
        {
            foreach (BattleUnit ally in state.Units)
            {
                if (ally != caller && ally.Team == caller.Team && ally.IsAlive && ally.Hp > 0 && BattleGrid.Distance(ally.Cell, caller.Cell) <= 1)
                {
                    ally.RageGiver = caller;
                }
            }
        }
    }
}
