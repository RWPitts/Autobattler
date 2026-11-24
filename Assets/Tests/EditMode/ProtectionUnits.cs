namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Small units for the protection tests (shields, Guard, Death Ward, Thorns, Rage). They shoot from anywhere
    /// unless said otherwise, so nobody walks and a fight's timing stays easy to read.
    /// </summary>
    internal static class ProtectionUnits
    {
        public const int SHIELD = 70;
        public const int THORNS = 12;
        public const int WARD_HEAL = 50;

        public static AbilityDefinition Sanctuary(int amount = SHIELD)
        {
            return new AbilityDefinition("Sanctuary", AbilityTargeting.SelfAndAdjacentAllies, AbilityEffect.Shield(amount));
        }

        public static AbilityDefinition Blessing(int amount = SHIELD)
        {
            return new AbilityDefinition("Blessing", AbilityTargeting.MostHurtAlly, AbilityEffect.Shield(amount));
        }

        /// <summary>Casts a shield as soon as it has attacked once; a long attack interval keeps it from casting again.</summary>
        public static UnitDefinition Warder(AbilityDefinition ability = null, int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL)
        {
            return new UnitDefinition("Warder", TestUnits.BIG_HP, 1, attackRange: 6, attackInterval: attackInterval, critEvery: 0, maxMana: 10,
                ability: ability ?? Sanctuary());
        }

        /// <summary>A shooter with a given damage that never crits and never dies.</summary>
        public static UnitDefinition Hitter(int damage, int armor = 0, int attackRange = 6, int maxHp = TestUnits.BIG_HP)
        {
            return new UnitDefinition("Hitter", maxHp, damage, armor: armor, attackRange: attackRange, critEvery: 0);
        }

        /// <summary>Blasts the nearest enemy and every enemy next to it with magic damage as soon as it can.</summary>
        public static UnitDefinition Blaster(int damage)
        {
            var blast = new AbilityDefinition("Blast", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, damage, 1));
            return new UnitDefinition("Blaster", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: 10, ability: blast);
        }

        public static UnitDefinition Guard(int maxHp = TestUnits.BIG_HP)
        {
            return new UnitDefinition("Guard", maxHp, 1, attackRange: 6, critEvery: 0, passive: UnitPassive.Guard);
        }

        public static UnitDefinition Ward(int maxHp = TestUnits.BIG_HP, int heal = WARD_HEAL)
        {
            return new UnitDefinition("Ward", maxHp, 1, attackRange: 6, critEvery: 0, passive: UnitPassive.DeathWard, passiveAmount: heal);
        }

        /// <summary>A melee unit that hits back at melee attackers.</summary>
        public static UnitDefinition Thorny(int damage = THORNS)
        {
            return new UnitDefinition("Thorny", TestUnits.BIG_HP, 1, critEvery: 0, passive: UnitPassive.Thorns, passiveAmount: damage);
        }

        /// <summary>A melee unit with Rage and a hundred HP, so half is 50.</summary>
        public static UnitDefinition Berserker(UnitPassive passive = UnitPassive.Rage)
        {
            return new UnitDefinition("Berserker", 100, 20, critEvery: 0, passive: passive);
        }

        public static UnitDefinition Mender(int heal = 200, int maxMana = 10)
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(heal));
            return new UnitDefinition("Mender", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: maxMana, ability: mend);
        }
    }
}
