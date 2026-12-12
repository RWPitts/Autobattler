namespace Autobattler.Simulation
{
    /// <summary>
    /// Shadow Step (Rogue capstone): after a Rogue's killing blow (a hit, not Thorns, poison or burn), once the tick's deaths are
    /// resolved, it leaps behind the lowest-HP enemy (or, with that cell taken, into the empty cell next to it nearest the Rogue) and
    /// attacks it at once. A new target, so the Rogue trait's first-attack crit applies. A Rogue that can't move, or finds no cell,
    /// stays and waits for its next killing blow.
    /// </summary>
    internal static class ShadowStep
    {
        /// <summary>The killer's hit dropped the victim: a Shadow Step leaps once the tick's deaths are resolved.</summary>
        public static void OnKillingBlow(BattleUnit killer, BattleUnit victim)
        {
            if (killer.HasCapstone(ClassCapstone.ShadowStep) && killer.Team != victim.Team)
            {
                killer.IsShadowStepReady = true;
            }
        }

        /// <summary>Leaps a ready Shadow Step next to its prey and returns the prey to attack; null when it stays.</summary>
        public static BattleUnit TryLeap(BattleState state, BattleUnit unit)
        {
            if (!unit.IsShadowStepReady)
            {
                return null;
            }

            unit.IsShadowStepReady = false;
            BattleUnit prey = unit.IsAlive && unit.Hp > 0 && unit.Status.CanMove(state.Tick) && !unit.IsCharging ? Targeting.FindWeakestEnemy(state, unit) : null;
            Cell? landing = prey != null ? LandingCell(state, unit, prey) : null;
            if (landing == null)
            {
                return null;
            }

            state.Emit(BattleEvent.CapstoneFired(state.Tick, unit.Id, prey.Id, ClassCapstone.ShadowStep));
            Cell from = unit.Cell;
            state.Grid.Move(unit, landing.Value);
            state.Emit(BattleEvent.Moved(state.Tick, unit.Id, from, landing.Value));
            unit.Target = prey;
            return prey;
        }

        /// <summary>The cell behind the prey (one row nearer its own side), else the empty cell next to it nearest the Rogue.</summary>
        private static Cell? LandingCell(BattleState state, BattleUnit unit, BattleUnit prey)
        {
            int back = prey.Team == Team.TeamB ? 1 : -1;
            var behind = new Cell(prey.Cell.Column, prey.Cell.Row + back);
            if (BattleGrid.IsInside(behind) && state.Grid.IsFree(behind))
            {
                return behind;
            }

            return state.Grid.FreeCellNextTo(prey.Cell, unit.Cell);
        }
    }
}
