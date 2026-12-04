namespace Autobattler.Simulation
{
    /// <summary>
    /// Sudden death ends fights that would otherwise stall: from <see cref="SimulationRules.SUDDEN_DEATH_START_TICKS"/>, once a
    /// second, every living unit of both sides (summons included) loses a growing share of its max HP. The loss goes straight
    /// to HP: no armor, magic resist or shield, no dodge, Guard or Death Ward, and no mana or when-hit effect. A unit it brings
    /// to 0 HP dies with the tick's other deaths.
    /// </summary>
    internal static class SuddenDeath
    {
        public static void Pulse(BattleState state)
        {
            int percent = SimulationRules.SuddenDeathPercent(state.Tick);
            if (percent == 0)
            {
                return;
            }

            foreach (BattleUnit unit in state.Units)
            {
                if (!unit.IsAlive || unit.Hp <= 0)
                {
                    continue;
                }

                int lost = System.Math.Min(unit.Hp, SimulationRules.SuddenDeathDamage(unit.MaxHp, percent));
                unit.Hp -= lost;
                state.Emit(BattleEvent.SuddenDeath(state.Tick, unit.Id, lost));
            }
        }
    }
}
