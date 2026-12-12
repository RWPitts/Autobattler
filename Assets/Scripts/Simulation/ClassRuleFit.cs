namespace Autobattler.Simulation
{
    /// <summary>
    /// Whether another class's base rule would do anything on a unit, which decides what Ascension offers. Judged on the unit's
    /// definition alone, so it is the same before every fight.
    /// </summary>
    public static class ClassRuleFit
    {
        public static bool Works(UnitDefinition definition, int classId)
        {
            switch (classId)
            {
                case ClassIds.PALADIN:
                case ClassIds.ROGUE:
                case ClassIds.DRUID:
                case ClassIds.BARBARIAN:
                    return true;
                case ClassIds.WIZARD:
                    return definition.MaxMana > 0;
                case ClassIds.RANGER:
                    return definition.AttackRange > 1;
                case ClassIds.WARLOCK:
                    return CastsOnEnemies(definition);
                case ClassIds.CLERIC:
                    return HasHealingMove(definition);
                default:
                    return false;
            }
        }

        /// <summary>A mana move cast on an enemy; a move on itself or on allies has no enemy to Curse.</summary>
        private static bool CastsOnEnemies(UnitDefinition definition)
        {
            AbilityDefinition ability = definition.Ability;
            return ability != null && definition.MaxMana > 0 && ability.Targeting != AbilityTargeting.Self
                && !AbilityDefinition.TargetsAllies(ability.Targeting);
        }

        private static bool HasHealingMove(UnitDefinition definition)
        {
            if (definition.Ability == null)
            {
                return false;
            }

            foreach (AbilityEffect effect in definition.Ability.Effects)
            {
                if (effect.Kind == AbilityEffectKind.Heal)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
