namespace Autobattler.Simulation
{
    /// <summary>
    /// Emberborn (2): an Emberborn unit's hits (basic attacks and moves) set the enemy Burning. (4): a Burning unit that falls,
    /// burned by a unit whose team has Emberborn (4), bursts: each living ally of it next to it starts Burning, credited to the
    /// same burner at the same pulse damage. Burns use the usual timing (see <see cref="SimulationRules.BURN_TICKS"/>).
    /// </summary>
    internal static class EmberbornFlames
    {
        /// <summary>A hit from <paramref name="source"/> landed on <paramref name="victim"/>; the burn starts with the tick's burns.</summary>
        public static void OnHit(BattleState state, PendingEffects pending, BattleUnit source, BattleUnit victim)
        {
            if (source.Team != victim.Team && state.HasOriginTrait(source, UnitOrigin.Emberborn, TraitRules.ORIGIN_SMALL))
            {
                pending.AddBurn(source, victim, source.ScaleByRank(TraitRules.EMBERBORN_BURN_PER_PULSE));
            }
        }

        /// <summary>A unit has just fallen: if it was Burning from an Emberborn (4) team, its neighbours catch fire with the next tick's burns.</summary>
        public static void OnFallen(BattleState state, PendingEffects pending, BattleUnit fallen)
        {
            DamageOverTime burn = fallen.Burn;
            if (!burn.IsActive(state.Tick) || burn.Source.Team == fallen.Team
                || !state.TraitsOf(burn.Source.Team).HasOrigin(UnitOrigin.Emberborn, TraitRules.ORIGIN_FULL))
            {
                return;
            }

            foreach (BattleUnit unit in state.Units)
            {
                if (unit != fallen && unit.Team == fallen.Team && unit.IsAlive && unit.Hp > 0 && BattleGrid.Distance(unit.Cell, fallen.Cell) <= 1)
                {
                    pending.AddBurn(burn.Source, unit, burn.PerPulse);
                }
            }
        }
    }
}
