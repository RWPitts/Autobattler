namespace Autobattler.Simulation
{
    /// <summary>
    /// Wizard rule: each Wizard starts the fight with some mana, on top of any gear's. Upgrade: when a Wizard casts, the nearest
    /// living ally with a mana bar, of any class, gains mana (ties to the lowest id; none, nothing). Both are told with ManaChanged
    /// events, as gear mana is.
    /// </summary>
    internal static class WizardFocus
    {
        public static void CheckFightStart(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (state.HasClassRule(unit, ClassIds.WIZARD))
                {
                    GearEffects.ChangeMana(state, unit, TraitRules.WIZARD_START_MANA);
                }
            }
        }

        /// <summary>The caster has just cast and emptied its mana.</summary>
        public static void OnCast(BattleState state, BattleUnit caster)
        {
            if (!state.HasClassUpgrade(caster, ClassIds.WIZARD))
            {
                return;
            }

            BattleUnit ally = GearEffects.NearestAlly(state, caster, needsManaBar: true);
            if (ally != null)
            {
                GearEffects.ChangeMana(state, ally, TraitRules.WIZARD_SHARE_MANA);
            }
        }
    }
}
