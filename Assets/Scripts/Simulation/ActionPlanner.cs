namespace Autobattler.Simulation
{
    /// <summary>
    /// Decides what one unit does this tick, from the start-of-tick snapshot. It changes nothing but the unit's
    /// own target and blocked cell, so the order units are planned in never matters.
    /// </summary>
    internal sealed class ActionPlanner
    {
        private readonly BattleState state;
        private readonly PathFinder pathFinder;
        private readonly AbilitySystem abilities;

        public ActionPlanner(BattleState state, PathFinder pathFinder, AbilitySystem abilities)
        {
            this.state = state;
            this.pathFinder = pathFinder;
            this.abilities = abilities;
        }

        public UnitIntent Plan(BattleUnit unit)
        {
            Cell? blockedCell = unit.BlockedCell;
            unit.BlockedCell = null;

            BattleUnit target = Targeting.EnsureTarget(state, unit);
            if (target == null || unit.Status.CannotAct(state.Tick))
            {
                return default;
            }

            if (unit.IsCharging)
            {
                return PlanCharge(unit, blockedCell);
            }

            if (unit.AttackCooldown == 0 && abilities.TryPlanCast(unit, blockedCell, out UnitIntent cast))
            {
                return cast;
            }

            if (BattleGrid.Distance(unit.Cell, target.Cell) <= unit.Definition.AttackRange)
            {
                return unit.AttackCooldown == 0 ? UnitIntent.Attack(target) : default;
            }

            return PlanMove(unit, target, blockedCell);
        }

        /// <summary>
        /// The next step of a Raider's charge. The charge ends, with an event if it had started, when the Raider has arrived or no step
        /// is open (a unit in the way, or a cell it lost a contest for). Between steps it waits.
        /// </summary>
        private UnitIntent PlanCharge(BattleUnit unit, Cell? blockedCell)
        {
            if (!FlankCharge.TryGetStep(state.Grid, unit, blockedCell, out Cell step))
            {
                unit.EndCharge();
                if (unit.ChargeAnnounced)
                {
                    state.Emit(BattleEvent.ChargeEnded(state.Tick, unit.Id, unit.Cell));
                }

                return default;
            }

            return unit.MoveCooldown > 0 || !unit.Status.CanMove(state.Tick) ? default : UnitIntent.Charge(step);
        }

        private UnitIntent PlanMove(BattleUnit unit, BattleUnit target, Cell? blockedCell)
        {
            if (unit.MoveCooldown > 0 || !unit.Status.CanMove(state.Tick))
            {
                return default;
            }

            bool hasStep = pathFinder.TryGetFirstStep(unit.Team, unit.Cell, target.Cell, unit.Definition.AttackRange, blockedCell, out Cell step);
            return hasStep ? UnitIntent.Move(step) : default;
        }
    }
}
