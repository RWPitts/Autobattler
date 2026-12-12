namespace Autobattler.Simulation
{
    /// <summary>
    /// Martyrdom (Cleric capstone): when the Cleric falls, every living ally is healed at once for a share of the Cleric's max HP
    /// (<see cref="SimulationRules.MARTYRDOM_HEAL_PERCENT"/>), with the usual healing cuts, and the healing past full HP becomes a
    /// shield from the Cleric.
    /// </summary>
    internal static class Martyrdom
    {
        public static void OnFallen(BattleState state, PendingEffects pending, BattleUnit fallen)
        {
            if (!fallen.HasCapstone(ClassCapstone.Martyrdom))
            {
                return;
            }

            int amount = fallen.MaxHp * SimulationRules.MARTYRDOM_HEAL_PERCENT / 100;
            bool isTold = false;
            foreach (BattleUnit ally in state.Units)
            {
                if (ally == fallen || ally.Team != fallen.Team || !ally.IsAlive || ally.Hp <= 0)
                {
                    continue;
                }

                if (!isTold)
                {
                    state.Emit(BattleEvent.CapstoneFired(state.Tick, fallen.Id, BattleEvent.NO_UNIT, ClassCapstone.Martyrdom));
                    isTold = true;
                }

                int overflow = pending.HealNow(fallen, ally, amount);
                if (overflow > 0)
                {
                    ally.AddShield(overflow, state.Tick, fallen);
                    state.Emit(BattleEvent.ShieldApplied(state.Tick, ally.Id, fallen.Id, overflow));
                }
            }
        }
    }
}
