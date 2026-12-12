namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Small units for the movement, summon and gold tests (a Raider, a Grove Keeper and its treant, a Cutpurse). The Keeper shoots from anywhere
    /// and casts as soon as it has attacked once (at tick 30, like <see cref="ShapeUnits.Caster"/>). The Keeper has no class, so it leaves no thornbush
    /// where it falls (the summon tests count the units grown); the treant keeps the Druid class id, which a grown unit's rule never uses.
    /// </summary>
    internal static class RosterUnits
    {
        public const int RAIDER_MOVE_INTERVAL = 9;
        public const int CHARGE_STEP_TICKS = RAIDER_MOVE_INTERVAL / SimulationRules.FLANK_SPEED_FACTOR;
        public const int TREANT_HP = 400;
        public const int KEEPER_FIRST_CAST_TICK = 30;

        /// <summary>A Raider that walks at 9 ticks a step, so its charge steps take 3.</summary>
        public static UnitDefinition Raider(int maxHp = 500, int attackDamage = 20)
        {
            return new UnitDefinition("Raider", maxHp, attackDamage, armor: 10, moveInterval: RAIDER_MOVE_INTERVAL, critEvery: 0, classId: 7, passive: UnitPassive.Flank);
        }

        public static UnitDefinition Treant(int maxHp = TREANT_HP, int attackDamage = 10)
        {
            return new UnitDefinition("Treant", maxHp, attackDamage, armor: 30, magicResist: 10, attackInterval: 24, moveInterval: 12, critEvery: 0, classId: 2);
        }

        public static AbilityDefinition SummonTreant(UnitDefinition treant)
        {
            return new AbilityDefinition("Summon Treant", AbilityTargeting.Self, AbilityEffect.Summon(treant));
        }

        /// <summary>A Grove Keeper that shoots from anywhere for 1 damage and grows a treant at tick 30 and every 40 ticks after.</summary>
        public static UnitDefinition Keeper(UnitDefinition treant, int maxHp = TestUnits.BIG_HP)
        {
            return new UnitDefinition("Keeper", maxHp, 1, attackRange: 6, critEvery: 0, maxMana: 10, ability: SummonTreant(treant));
        }

        /// <summary>A melee Cutpurse that never crits.</summary>
        public static UnitDefinition Cutpurse(int attackDamage = 100, int maxHp = TestUnits.BIG_HP)
        {
            return new UnitDefinition("Cutpurse", maxHp, attackDamage, critEvery: 0, classId: 1, passive: UnitPassive.Pickpocket);
        }

        /// <summary>A ranged Pickpocket unit whose first cast (tick 30) is a bolt: it gives a thief a kill by cast.</summary>
        public static UnitDefinition BoltThief(int boltDamage)
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, boltDamage));
            return new UnitDefinition("BoltThief", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: 10, ability: bolt, passive: UnitPassive.Pickpocket);
        }

        /// <summary>A unit that never moves or attacks and has little HP: something to kill.</summary>
        public static UnitDefinition Victim(int maxHp = 50)
        {
            return new UnitDefinition("Victim", maxHp, 1, attackRange: 6, attackInterval: 100000, critEvery: 0);
        }
    }
}
