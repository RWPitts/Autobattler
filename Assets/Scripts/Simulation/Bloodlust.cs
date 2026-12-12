namespace Autobattler.Simulation
{
    /// <summary>
    /// Bloodlust (Barbarian capstone): each enemy that falls next to the Barbarian makes its hits deal
    /// <see cref="SimulationRules.BLOODLUST_PERCENT_PER_FALL"/> percent more for the rest of the fight (see <see cref="ClassDamage"/>).
    /// </summary>
    internal static class Bloodlust
    {
        /// <summary>A unit has just fallen: every living Bloodlust enemy next to it counts one more.</summary>
        public static void OnFallen(BattleState state, BattleUnit fallen)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.HasCapstone(ClassCapstone.Bloodlust) && unit.Team != fallen.Team && unit.IsAlive && unit.Hp > 0
                    && BattleGrid.Distance(unit.Cell, fallen.Cell) <= 1)
                {
                    unit.CapstoneStacks++;
                    state.Emit(BattleEvent.CapstoneFired(state.Tick, unit.Id, fallen.Id, ClassCapstone.Bloodlust));
                }
            }
        }

        /// <summary>The percent the source's hits gain from Bloodlust.</summary>
        public static int DealtPercent(BattleUnit source)
        {
            return source.HasCapstone(ClassCapstone.Bloodlust) ? source.CapstoneStacks * SimulationRules.BLOODLUST_PERCENT_PER_FALL : 0;
        }
    }
}
