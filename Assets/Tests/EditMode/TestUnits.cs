using System.Collections.Generic;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Placeholder units for the tests. They are not the real roster.</summary>
    internal static class TestUnits
    {
        public const int BIG_HP = 100000;

        private static readonly AbilityDefinition BACKLINE_LEAP = new AbilityDefinition(
            "Backline Leap", AbilityTargeting.EnemyBackline, AbilityEffect.Leap(), AbilityEffect.Damage(DamageType.Physical, 120));

        private static readonly AbilityDefinition FIREBALL = new AbilityDefinition(
            "Fireball", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 90, 1));

        private static readonly AbilityDefinition MEND = new AbilityDefinition(
            "Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(100));

        public static UnitDefinition Tank()
        {
            return new UnitDefinition("Tank", maxHp: 600, attackDamage: 20, armor: 40, magicResist: 20, classId: 0);
        }

        public static UnitDefinition Diver()
        {
            return new UnitDefinition("Diver", maxHp: 350, attackDamage: 35, armor: 10, moveInterval: 8, maxMana: 50, classId: 1, ability: BACKLINE_LEAP);
        }

        public static UnitDefinition Archer()
        {
            return new UnitDefinition("Archer", maxHp: 300, attackDamage: 30, armor: 5, attackRange: 4, attackInterval: 15, classId: 2);
        }

        public static UnitDefinition Mage()
        {
            return new UnitDefinition("Mage", maxHp: 280, attackDamage: 15, attackDamageType: DamageType.Magic, magicResist: 15,
                attackRange: 3, attackInterval: 25, maxMana: 60, classId: 3, ability: FIREBALL);
        }

        public static UnitDefinition Healer()
        {
            return new UnitDefinition("Healer", maxHp: 300, attackDamage: 10, attackDamageType: DamageType.Magic, magicResist: 10,
                attackRange: 3, maxMana: 40, classId: 4, ability: MEND);
        }

        public static UnitDefinition Shieldbearer()
        {
            return new UnitDefinition("Shieldbearer", maxHp: 500, attackDamage: 18, armor: 30, classId: 0, passive: UnitPassive.Guard);
        }

        public static UnitDefinition Templar()
        {
            return new UnitDefinition("Templar", maxHp: 550, attackDamage: 22, armor: 30, magicResist: 30, maxMana: 70, classId: 0,
                ability: ProtectionUnits.Sanctuary(120));
        }

        public static UnitDefinition HighPriest()
        {
            return new UnitDefinition("High Priest", maxHp: 320, attackDamage: 12, attackDamageType: DamageType.Magic, magicResist: 30,
                attackRange: 3, classId: 4, passive: UnitPassive.DeathWard, passiveAmount: 100);
        }

        public static UnitDefinition Bramblekin()
        {
            return new UnitDefinition("Bramblekin", maxHp: 480, attackDamage: 14, armor: 20, classId: 2, passive: UnitPassive.Thorns, passiveAmount: 12);
        }

        public static UnitDefinition Berserker()
        {
            return new UnitDefinition("Berserker", maxHp: 520, attackDamage: 34, attackInterval: 22, classId: 7, passive: UnitPassive.Rage);
        }

        public static UnitDefinition Frostcaller()
        {
            return new UnitDefinition("Frostcaller", maxHp: 300, attackDamage: 20, attackDamageType: DamageType.Magic, magicResist: 10,
                attackRange: 3, classId: 3, passive: UnitPassive.RimBurst);
        }

        public static UnitDefinition Stormcaller()
        {
            var bolt = new AbilityDefinition("Lightning Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 110, area: AbilityArea.Lane));
            return new UnitDefinition("Stormcaller", maxHp: 280, attackDamage: 16, attackDamageType: DamageType.Magic, magicResist: 10,
                attackRange: 3, attackInterval: 22, maxMana: 60, classId: 3, ability: bolt);
        }

        public static UnitDefinition Longbow()
        {
            var volley = new AbilityDefinition("Volley", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 70, area: AbilityArea.Row));
            return new UnitDefinition("Longbow", maxHp: 300, attackDamage: 24, armor: 5, attackRange: 4, attackInterval: 18, maxMana: 70, classId: 5, ability: volley);
        }

        public static UnitDefinition Sharpshooter()
        {
            return new UnitDefinition("Sharpshooter", maxHp: 280, attackDamage: 40, attackRange: 5, attackInterval: 24, classId: 5, passive: UnitPassive.Deadeye);
        }

        public static UnitDefinition Hexer()
        {
            var hex = new AbilityDefinition("Hex", AbilityTargeting.CurrentTarget, AbilityEffect.Hex(100));
            return new UnitDefinition("Hexer", maxHp: 300, attackDamage: 22, attackDamageType: DamageType.Magic, magicResist: 15,
                attackRange: 3, maxMana: 50, classId: 6, ability: hex);
        }

        public static UnitDefinition Plaguebringer()
        {
            var blight = new AbilityDefinition("Blight", AbilityTargeting.CurrentTarget, AbilityEffect.Poison(45));
            return new UnitDefinition("Plaguebringer", maxHp: 340, attackDamage: 24, attackDamageType: DamageType.Magic, magicResist: 20,
                attackRange: 3, maxMana: 70, classId: 6, ability: blight);
        }

        public static IReadOnlyList<UnitDefinition> AllTypes()
        {
            return new[]
            {
                Tank(), Diver(), Archer(), Mage(), Healer(), Shieldbearer(), Templar(), HighPriest(), Bramblekin(), Berserker(),
                Frostcaller(), Stormcaller(), Longbow(), Sharpshooter(), Hexer(), Plaguebringer(),
                RosterUnits.Raider(), RosterUnits.Keeper(RosterUnits.Treant(), 150), RosterUnits.Cutpurse(30, 150)
            };
        }

        /// <summary>A unit that never has to move: its range covers the whole board.</summary>
        public static UnitDefinition Turret(int maxHp = BIG_HP, int attackDamage = 1, int armor = 0)
        {
            return new UnitDefinition("Turret", maxHp, attackDamage, armor: armor, attackRange: 6);
        }

        public static UnitDefinition Melee(
            int maxHp = BIG_HP,
            int attackDamage = 1,
            int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL,
            int moveInterval = SimulationRules.DEFAULT_MOVE_INTERVAL,
            int armor = 0,
            int critEvery = SimulationRules.DEFAULT_CRIT_EVERY,
            int maxMana = SimulationRules.DEFAULT_MAX_MANA,
            int classId = 0,
            AbilityDefinition ability = null)
        {
            return new UnitDefinition("Melee", maxHp, attackDamage, armor: armor, attackInterval: attackInterval, moveInterval: moveInterval,
                critEvery: critEvery, maxMana: maxMana, classId: classId, ability: ability);
        }

        /// <summary>A unit that shoots from anywhere on the board.</summary>
        public static UnitDefinition Shooter(
            int maxHp = BIG_HP,
            int attackDamage = 1,
            int maxMana = SimulationRules.DEFAULT_MAX_MANA,
            AbilityDefinition ability = null)
        {
            return new UnitDefinition("Shooter", maxHp, attackDamage, attackRange: 6, maxMana: maxMana, ability: ability);
        }
    }
}
