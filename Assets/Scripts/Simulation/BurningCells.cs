namespace Autobattler.Simulation
{
    /// <summary>
    /// A burning cell (the Fireball family's second effect): a cell lit on tick t burns through tick t + <see cref="SimulationRules.BURNING_CELL_TICKS"/>
    /// and burns out at the end of that tick. Every tick, each living enemy of the fire's side standing on it that isn't already Burning starts
    /// Burning: the usual burn, from the unit that lit it. It is checked by position, so a unit that is swapped, pushed or grown onto the cell
    /// catches fire too. A fire outlives its owner, a fire is one per cell and side (lighting it again refreshes it), and the two sides'
    /// fires can burn on the same cell.
    /// </summary>
    internal static class BurningCells
    {
        /// <summary>Lights the cell for the owner's side, or refreshes the fire already there for that side; tells the event.</summary>
        public static void Light(BattleState state, BattleUnit owner, Team side, Cell cell, int perPulse)
        {
            var fire = new CellFire(owner, side, cell, perPulse, state.Tick + SimulationRules.BURNING_CELL_TICKS);
            int index = state.Fires.FindIndex(other => other.Cell == cell && other.Side == side);
            if (index >= 0)
            {
                state.Fires[index] = fire;
            }
            else
            {
                state.Fires.Add(fire);
            }

            state.Emit(BattleEvent.CellFireLit(state.Tick, owner.Id, cell, SimulationRules.BURNING_CELL_TICKS));
        }

        /// <summary>Sets Burning every living enemy standing on a fire that isn't Burning yet.</summary>
        public static void Check(BattleState state)
        {
            foreach (CellFire fire in state.Fires)
            {
                foreach (BattleUnit unit in state.Units)
                {
                    if (unit.IsAlive && unit.Hp > 0 && unit.Team != fire.Side && unit.Cell == fire.Cell && !unit.Burn.IsActive(state.Tick))
                    {
                        unit.Burn.Start(fire.Owner, fire.PerPulse, state.Tick);
                        state.Emit(BattleEvent.BurnApplied(state.Tick, unit.Id, fire.Owner.Id, unit.Burn.Duration));
                    }
                }
            }
        }

        /// <summary>Puts out the fires whose last tick this is, each with its event.</summary>
        public static void EndExpired(BattleState state)
        {
            for (int i = 0; i < state.Fires.Count; i++)
            {
                CellFire fire = state.Fires[i];
                if (fire.LastTick <= state.Tick)
                {
                    state.Fires.RemoveAt(i--);
                    state.Emit(BattleEvent.CellFireEnded(state.Tick, fire.Owner.Id, fire.Cell));
                }
            }
        }
    }
}
