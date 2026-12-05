namespace Autobattler.Simulation
{
    /// <summary>
    /// Wizard (2): each Wizard starts the fight with some mana, on top of any gear's. (3): when a Wizard casts, every other living
    /// Wizard on its team gains mana. Both are told with ManaChanged events, as gear mana is.
    /// </summary>
    internal static class WizardFocus
    {
        public static void CheckFightStart(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (state.HasClassTrait(unit, ClassIds.WIZARD, TraitRules.CLASS_SMALL))
                {
                    GearEffects.ChangeMana(state, unit, TraitRules.WIZARD_START_MANA);
                }
            }
        }

        /// <summary>The caster has just cast and emptied its mana.</summary>
        public static void OnCast(BattleState state, BattleUnit caster)
        {
            if (!state.HasClassTrait(caster, ClassIds.WIZARD, TraitRules.CLASS_FULL))
            {
                return;
            }

            foreach (BattleUnit unit in state.Units)
            {
                if (unit != caster && unit.IsAlive && unit.Hp > 0 && state.HasClassTrait(unit, ClassIds.WIZARD, TraitRules.CLASS_FULL)
                    && unit.Team == caster.Team)
                {
                    GearEffects.ChangeMana(state, unit, TraitRules.WIZARD_SHARE_MANA);
                }
            }
        }
    }
}
