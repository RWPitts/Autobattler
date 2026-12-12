using System;

namespace Autobattler.Simulation
{
    public enum AbilityEffectKind
    {
        Damage,
        Heal,
        Leap,
        Stun,
        Root,
        Shield,
        Hex,
        Poison,
        Summon,
        Swap,
        Push,
        Charm,
        Chill,
        Burn,
        DrainMana,
        Arc,
        Lifesteal,
        ManaBlock,
        Cleanse,
        BurnCell,
        AttackSpeedPerHit
    }

    /// <summary>
    /// Which enemies an area effect (damage, stun, root, hex, poison, push, charm, chill, burn, mana drain, mana block) reaches around the
    /// target it is cast on. New values go at the end: unit assets store the number.
    /// </summary>
    public enum AbilityArea
    {
        /// <summary>The cells within the effect's Chebyshev radius of the target (radius 0 is the target alone).</summary>
        Radius,

        /// <summary>Every enemy in the target's lane (its column).</summary>
        Lane,

        /// <summary>Every enemy in the target's row (that team's front, middle or back row).</summary>
        Row,

        /// <summary>The cells within the effect's Chebyshev radius of the caster (at least 1), wherever its target stands.</summary>
        AroundCaster
    }

    /// <summary>One building block of an ability. Build them with the static methods.</summary>
    public readonly struct AbilityEffect
    {
        private AbilityEffect(AbilityEffectKind kind, DamageType damageType, int amount, int radius, AbilityArea area, UnitDefinition summoned = null, int delayTicks = 0)
        {
            Kind = kind;
            DamageType = damageType;
            Amount = amount;
            Radius = radius;
            Area = area;
            Summoned = summoned;
            DelayTicks = delayTicks;
        }

        public AbilityEffectKind Kind { get; }
        public DamageType DamageType { get; }

        /// <summary>
        /// Damage, healing, shield, poison-pulse or arc strength for those effects, as the rank 1 amount (the caster's rank scales
        /// it like attack damage); the duration in ticks for stun, root, hex, charm, chill and mana block (which ranks do not scale); the
        /// cells of a push (positive pushes back, away from the caster's side; negative pulls forward); the percent of the
        /// move's damage a lifesteal heals; the percent faster per enemy hit of an attack-speed bonus. Unused by a leap, swap, summon, burn, mana drain, cleanse and burning cell.
        /// </summary>
        public int Amount { get; }

        /// <summary>For an area effect with the Radius or AroundCaster area, and for heal, shield and cleanse: the Chebyshev radius that is reached. 0 reaches the target alone.</summary>
        public int Radius { get; }

        /// <summary>For an area effect: whether it reaches a radius around the target, the target's lane, the target's row or a radius around the caster.</summary>
        public AbilityArea Area { get; }

        /// <summary>For a chill: the ticks it waits after the cast before it lands (Hamstring's chill waits out the root). 0 for every other effect.</summary>
        public int DelayTicks { get; }

        /// <summary>For a summon: the unit that grows, at rank 1 stats (the summoner's rank scales its HP and damage like any unit's). Null for every other effect.</summary>
        public UnitDefinition Summoned { get; }

        public static AbilityEffect Damage(DamageType damageType, int amount, int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            RequirePositive(amount, nameof(amount));
            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.Damage, damageType, amount, radius, area);
        }

        /// <summary>Heals each ally the ability reaches; a radius also heals every ally within it of a single ally target.</summary>
        public static AbilityEffect Heal(int amount, int radius = 0)
        {
            RequirePositive(amount, nameof(amount));
            RequireAreaRadius(radius, AbilityArea.Radius);
            return new AbilityEffect(AbilityEffectKind.Heal, DamageType.Physical, amount, radius, AbilityArea.Radius);
        }

        /// <summary>
        /// Frees each ally the ability reaches of ONE effect: the first it has of stun, freeze, root, poison (burning stays). It lands
        /// before the tick's healing, so a poisoned ally gets the full heal; a radius reaches allies around a single ally target like a heal.
        /// </summary>
        public static AbilityEffect Cleanse(int radius = 0)
        {
            RequireAreaRadius(radius, AbilityArea.Radius);
            return new AbilityEffect(AbilityEffectKind.Cleanse, DamageType.Physical, 0, radius, AbilityArea.Radius);
        }

        /// <summary>
        /// Sets the target's cell on fire for <see cref="SimulationRules.BURNING_CELL_TICKS"/>: an enemy of the caster's side standing there
        /// that isn't Burning starts Burning (see <see cref="BurningCells"/>). On a Self move it burns the cell of the nearest enemy the burst reaches.
        /// </summary>
        public static AbilityEffect BurnCell()
        {
            return new AbilityEffect(AbilityEffectKind.BurnCell, DamageType.Magic, 0, 0, AbilityArea.Radius);
        }

        /// <summary>The caster attacks <paramref name="percentPerEnemy"/> percent faster for <see cref="SimulationRules.CLEAVE_SPEED_TICKS"/> for each enemy the move's damage reached; a new one replaces the old bonus.</summary>
        public static AbilityEffect AttackSpeedPerHit(int percentPerEnemy)
        {
            RequirePositive(percentPerEnemy, nameof(percentPerEnemy));
            return new AbilityEffect(AbilityEffectKind.AttackSpeedPerHit, DamageType.Physical, percentPerEnemy, 0, AbilityArea.Radius);
        }

        /// <summary>
        /// Gives each ally the ability reaches a shield that takes damage before HP and fades after <see cref="SimulationRules.SHIELD_TICKS"/>;
        /// a radius also shields every ally within it of a single ally target.
        /// </summary>
        public static AbilityEffect Shield(int amount, int radius = 0)
        {
            RequirePositive(amount, nameof(amount));
            RequireAreaRadius(radius, AbilityArea.Radius);
            return new AbilityEffect(AbilityEffectKind.Shield, DamageType.Physical, amount, radius, AbilityArea.Radius);
        }

        /// <summary>Jumps next to the target. Only valid on abilities that target the enemy backline.</summary>
        public static AbilityEffect Leap()
        {
            return new AbilityEffect(AbilityEffectKind.Leap, DamageType.Physical, 0, 0, AbilityArea.Radius);
        }

        public static AbilityEffect Stun(int ticks, int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            RequirePositive(ticks, nameof(ticks));
            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.Stun, DamageType.Physical, ticks, radius, area);
        }

        public static AbilityEffect Root(int ticks, int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            RequirePositive(ticks, nameof(ticks));
            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.Root, DamageType.Physical, ticks, radius, area);
        }

        /// <summary>Halves the target's armor and magic resist for this many ticks. A second hex refreshes it; it never stacks.</summary>
        public static AbilityEffect Hex(int ticks, int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            RequirePositive(ticks, nameof(ticks));
            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.Hex, DamageType.Physical, ticks, radius, area);
        }

        /// <summary>
        /// Poisons every enemy in its area around the target (within the radius, or the target's lane or row): magic damage every
        /// <see cref="SimulationRules.POISON_PULSE_TICKS"/> for <see cref="SimulationRules.POISON_TICKS"/>, and half healing while it
        /// lasts. A new poison replaces the old one.
        /// </summary>
        public static AbilityEffect Poison(int amountPerPulse, int radius = 1, AbilityArea area = AbilityArea.Radius)
        {
            RequirePositive(amountPerPulse, nameof(amountPerPulse));
            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.Poison, DamageType.Magic, amountPerPulse, radius, area);
        }

        /// <summary>
        /// Grows <paramref name="unit"/> for the caster's team in the empty cell in front of the caster (or the nearest empty cell on the
        /// caster's side). The new unit fights until the fight ends and counts as a unit for ending it. Only valid on abilities that target the caster.
        /// </summary>
        public static AbilityEffect Summon(UnitDefinition unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            return new AbilityEffect(AbilityEffectKind.Summon, DamageType.Physical, 0, 0, AbilityArea.Radius, unit);
        }

        /// <summary>Swaps cells with the target, so the caster stands where the target stood and the target lands in the caster's cell. Only valid on abilities that target the enemy backline.</summary>
        public static AbilityEffect Swap()
        {
            return new AbilityEffect(AbilityEffectKind.Swap, DamageType.Physical, 0, 0, AbilityArea.Radius);
        }

        /// <summary>
        /// Pushes every enemy in its area <paramref name="cells"/> cells back, away from the caster's side, or pulls them forward
        /// for a negative number. A unit stops at the board's edge or an occupied cell. Pushes land first, before the tick's damage.
        /// </summary>
        public static AbilityEffect Push(int cells, int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            if (cells == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cells), "A push moves at least one cell.");
            }

            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.Push, DamageType.Physical, cells, radius, area);
        }

        /// <summary>Charms every enemy in its area for this many ticks: it can't attack or cast but still moves.</summary>
        public static AbilityEffect Charm(int ticks, int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            RequirePositive(ticks, nameof(ticks));
            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.Charm, DamageType.Physical, ticks, radius, area);
        }

        /// <summary>Chills every enemy in its area for this many ticks (it attacks slower), landing <paramref name="delayTicks"/> after the cast.</summary>
        public static AbilityEffect Chill(int ticks, int radius = 0, AbilityArea area = AbilityArea.Radius, int delayTicks = 0)
        {
            RequirePositive(ticks, nameof(ticks));
            RequireAreaRadius(radius, area);
            if (delayTicks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(delayTicks));
            }

            return new AbilityEffect(AbilityEffectKind.Chill, DamageType.Physical, ticks, radius, area, delayTicks: delayTicks);
        }

        /// <summary>Sets every enemy in its area Burning, as an Emberborn hit does (see <see cref="TraitRules.EMBERBORN_BURN_PER_PULSE"/>).</summary>
        public static AbilityEffect Burn(int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.Burn, DamageType.Magic, 0, radius, area);
        }

        /// <summary>Empties the mana of every enemy in its area, after the tick's damage has landed (so the hit's mana goes too).</summary>
        public static AbilityEffect DrainMana(int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.DrainMana, DamageType.Physical, 0, radius, area);
        }

        /// <summary>Mana-blocks every enemy in its area for this many ticks: it gains no mana meanwhile.</summary>
        public static AbilityEffect ManaBlock(int ticks, int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            RequirePositive(ticks, nameof(ticks));
            RequireAreaRadius(radius, area);
            return new AbilityEffect(AbilityEffectKind.ManaBlock, DamageType.Physical, ticks, radius, area);
        }

        /// <summary>Arcs from the last enemy the move's damage reached to the nearest enemy in a lane next to it, for this much magic damage.</summary>
        public static AbilityEffect Arc(int amount)
        {
            RequirePositive(amount, nameof(amount));
            return new AbilityEffect(AbilityEffectKind.Arc, DamageType.Magic, amount, 0, AbilityArea.Radius);
        }

        /// <summary>The caster heals this percent of the damage the move's hits deal (its arc included, not its poison).</summary>
        public static AbilityEffect Lifesteal(int percent)
        {
            RequirePositive(percent, nameof(percent));
            return new AbilityEffect(AbilityEffectKind.Lifesteal, DamageType.Physical, percent, 0, AbilityArea.Radius);
        }

        private static void RequireAreaRadius(int radius, AbilityArea area)
        {
            bool takesRadius = area == AbilityArea.Radius || area == AbilityArea.AroundCaster;
            if (radius < 0 || (!takesRadius && radius != 0) || (area == AbilityArea.AroundCaster && radius == 0))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), "A radius goes with the Radius area, and AroundCaster needs one.");
            }
        }

        private static void RequirePositive(int value, string name)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }
    }
}
