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
            if (unit.IsBlocker)
            {
                return default;
            }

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

            bool isCharmed = unit.Status.IsCharmed(state.Tick);
            if (!isCharmed && unit.AttackCooldown == 0 && abilities.TryPlanCast(unit, blockedCell, out UnitIntent cast))
            {
                return cast;
            }

            if (Targeting.CanShoot(unit, target))
            {
                return unit.AttackCooldown == 0 && !isCharmed ? UnitIntent.Attack(target) : default;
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
                FlankCharge.End(state, unit);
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

            bool hasStep = pathFinder.TryGetFirstStep(unit.Team, unit.Cell, target.Cell, unit.AttackRange, blockedCell, out Cell step);
            return hasStep ? UnitIntent.Move(step) : default;
        }
    }
}
