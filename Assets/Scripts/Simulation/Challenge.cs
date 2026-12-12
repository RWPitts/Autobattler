namespace Autobattler.Simulation
{
    /// <summary>
    /// Challenge (Paladin capstone): at the start of the fight, and each time a shield on it breaks, every enemy within
    /// <see cref="SimulationRules.CHALLENGE_RANGE"/> cells is taunted for <see cref="SimulationRules.CHALLENGE_TAUNT_TICKS"/>: it must
    /// target the Paladin (see <see cref="Targeting.EnsureTarget"/>). A new taunt refreshes the time and takes the newest taunter. The
    /// taunt ends when its Paladin falls.
    /// </summary>
    internal static class Challenge
    {
        public static void CheckFightStart(BattleState state)
        {
            if (!state.HasCapstone(ClassCapstone.Challenge))
            {
                return;
            }

            foreach (BattleUnit unit in state.Units)
            {
                if (unit.HasCapstone(ClassCapstone.Challenge))
                {
                    Taunt(state, unit);
                }
            }
        }

        /// <summary>A shield on the unit has just broken (it went from above 0 to 0 while taking damage): a Challenge Paladin taunts again.</summary>
        public static void OnShieldBroken(BattleState state, BattleUnit unit)
        {
            if (unit.HasCapstone(ClassCapstone.Challenge) && IsUp(unit))
            {
                Taunt(state, unit);
            }
        }

        /// <summary>The living, targetable Paladin that taunts the unit right now; null when no taunt holds.</summary>
        public static BattleUnit TaunterOf(BattleState state, BattleUnit unit)
        {
            BattleUnit taunter = unit.Taunter;
            if (taunter == null || !unit.Status.IsActive(StatusKind.Taunt, state.Tick) || !IsUp(taunter) || taunter.Team == unit.Team
                || RogueAmbush.IsHidden(state, taunter))
            {
                return null;
            }

            return taunter;
        }

        /// <summary>Ends, with its StatusEnded event, the taunt of every unit the fallen Paladin taunted.</summary>
        public static void OnFallen(BattleState state, BattleUnit fallen)
        {
            if (!fallen.HasCapstone(ClassCapstone.Challenge))
            {
                return;
            }

            foreach (BattleUnit unit in state.Units)
            {
                if (unit.Taunter == fallen)
                {
                    Cleanse.EndStatus(state, unit, StatusKind.Taunt);
                }
            }
        }

        /// <summary>Taunts every enemy in range; a pulse that reaches one is told once, before its first taunt (no immunity blocks a taunt).</summary>
        private static void Taunt(BattleState state, BattleUnit paladin)
        {
            bool isTold = false;
            foreach (BattleUnit enemy in state.Units)
            {
                if (enemy.Team == paladin.Team || !IsUp(enemy) || enemy.IsBlocker || BattleGrid.Distance(paladin.Cell, enemy.Cell) > SimulationRules.CHALLENGE_RANGE)
                {
                    continue;
                }

                if (!isTold)
                {
                    state.Emit(BattleEvent.CapstoneFired(state.Tick, paladin.Id, BattleEvent.NO_UNIT, ClassCapstone.Challenge));
                    isTold = true;
                }

                if (Immunities.TryApplyNow(state, paladin, enemy, StatusKind.Taunt, SimulationRules.CHALLENGE_TAUNT_TICKS))
                {
                    enemy.Taunter = paladin;
                    enemy.Target = paladin;
                }
            }
        }

        private static bool IsUp(BattleUnit unit)
        {
            return unit.IsAlive && unit.Hp > 0;
        }
    }
}
