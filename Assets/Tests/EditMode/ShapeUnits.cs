namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Small units for the shapes-and-debuffs tests (lane and row areas, Deadeye, Rime Burst, Hex, poison). The casters
    /// shoot from anywhere and cast as soon as they have attacked once; the victims are statues that never move and never
    /// attack, so a fight's timing stays easy to read.
    /// </summary>
    internal static class ShapeUnits
    {
        public const int FIRST_CAST_TICK = 30;

        /// <summary>
        /// Attacks at tick 10 (mana 10, full) and casts at tick 30, then again every 40 ticks (attack, cast). Casts at the nearest enemy,
        /// which for a team A unit at (3, 0) and statues in rows 3 to 5 is the statue closest to the midline in the lowest column.
        /// </summary>
        public static UnitDefinition Caster(AbilityDefinition ability, int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL, int maxMana = 10,
            UnitPassive passive = UnitPassive.None, int critEvery = 0)
        {
            return new UnitDefinition("Caster", TestUnits.BIG_HP, 1, attackRange: 6, attackInterval: attackInterval, critEvery: critEvery, maxMana: maxMana,
                ability: ability, passive: passive);
        }

        public static AbilityDefinition LaneBolt(int damage)
        {
            return new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, damage, area: AbilityArea.Lane));
        }

        public static AbilityDefinition RowVolley(int damage)
        {
            return new AbilityDefinition("Volley", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, damage, area: AbilityArea.Row));
        }

        public static AbilityDefinition Hex(int ticks = 100)
        {
            return new AbilityDefinition("Hex", AbilityTargeting.CurrentTarget, AbilityEffect.Hex(ticks));
        }

        public static AbilityDefinition Blight(int perPulse, int radius = 1)
        {
            return new AbilityDefinition("Blight", AbilityTargeting.CurrentTarget, AbilityEffect.Poison(perPulse, radius));
        }

        /// <summary>A unit that never moves (its range covers the board) and never attacks (its first attack is thousands of ticks away).</summary>
        public static UnitDefinition Statue(int maxHp = TestUnits.BIG_HP, int armor = 0, int magicResist = 0, int maxMana = 0, AbilityDefinition ability = null,
            UnitPassive passive = UnitPassive.None, int passiveAmount = 0)
        {
            return new UnitDefinition("Statue", maxHp, 1, armor: armor, magicResist: magicResist, attackRange: 6, attackInterval: 100000, critEvery: 0,
                maxMana: maxMana, ability: ability, passive: passive, passiveAmount: passiveAmount);
        }

        /// <summary>A ranged unit that hits for a given damage every second, and never crits.</summary>
        public static UnitDefinition Hitter(int damage, DamageType type = DamageType.Physical, int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL)
        {
            return new UnitDefinition("Hitter", TestUnits.BIG_HP, damage, attackDamageType: type, attackRange: 6, attackInterval: attackInterval, critEvery: 0);
        }

        /// <summary>A ranged Deadeye with a long range that never crits.</summary>
        public static UnitDefinition Sniper(int damage = 100, int attackRange = 6)
        {
            return new UnitDefinition("Sniper", TestUnits.BIG_HP, damage, attackRange: attackRange, critEvery: 0, passive: UnitPassive.Deadeye);
        }

        /// <summary>A Frostcaller that never attacks anyone to death: 1 damage. With a long range it never has to move.</summary>
        public static UnitDefinition Frost(int attackRange = 1)
        {
            return new UnitDefinition("Frost", TestUnits.BIG_HP, 1, attackRange: attackRange, critEvery: 0, passive: UnitPassive.RimBurst);
        }

        /// <summary>A melee walker that hits for 1 every second.</summary>
        public static UnitDefinition Walker()
        {
            return new UnitDefinition("Walker", TestUnits.BIG_HP, 1, critEvery: 0);
        }
    }
}
