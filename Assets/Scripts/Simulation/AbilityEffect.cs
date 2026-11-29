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
        Swap
    }

    /// <summary>Which enemies a damage, stun, root, hex or poison effect reaches around the target it is cast on.</summary>
    public enum AbilityArea
    {
        /// <summary>The cells within the effect's Chebyshev radius of the target (radius 0 is the target alone).</summary>
        Radius,

        /// <summary>Every enemy in the target's lane (its column).</summary>
        Lane,

        /// <summary>Every enemy in the target's row (that team's front, middle or back row).</summary>
        Row
    }

    /// <summary>One building block of an ability. Build them with the static methods.</summary>
    public readonly struct AbilityEffect
    {
        private AbilityEffect(AbilityEffectKind kind, DamageType damageType, int amount, int radius, AbilityArea area, UnitDefinition summoned = null)
        {
            Kind = kind;
            DamageType = damageType;
            Amount = amount;
            Radius = radius;
            Area = area;
            Summoned = summoned;
        }

        public AbilityEffectKind Kind { get; }
        public DamageType DamageType { get; }

        /// <summary>
        /// Damage, healing, shield or poison-pulse strength for those effects, as the rank 1 amount (the caster's rank scales
        /// it like attack damage), and the duration in ticks for stun, root and hex (which ranks do not scale).
        /// </summary>
        public int Amount { get; }

        /// <summary>For damage, stun, root and hex with the Radius area, and for poison, heal and shield: the Chebyshev radius around the target that is reached. 0 reaches the target alone.</summary>
        public int Radius { get; }

        /// <summary>For damage, stun, root, hex and poison: whether it reaches a radius around the target, the target's lane or the target's row.</summary>
        public AbilityArea Area { get; }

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

        private static void RequireAreaRadius(int radius, AbilityArea area)
        {
            if (radius < 0 || (area != AbilityArea.Radius && radius != 0))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), "A radius goes with the Radius area only.");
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
