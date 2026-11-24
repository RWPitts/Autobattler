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
        Poison
    }

    /// <summary>Which enemies a damage effect reaches around the target it is cast on.</summary>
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
        private AbilityEffect(AbilityEffectKind kind, DamageType damageType, int amount, int radius, AbilityArea area)
        {
            Kind = kind;
            DamageType = damageType;
            Amount = amount;
            Radius = radius;
            Area = area;
        }

        public AbilityEffectKind Kind { get; }
        public DamageType DamageType { get; }

        /// <summary>
        /// Damage, healing, shield or poison-pulse strength for those effects, as the rank 1 amount (the caster's rank scales
        /// it like attack damage), and the duration in ticks for stun, root and hex (which ranks do not scale).
        /// </summary>
        public int Amount { get; }

        /// <summary>For damage with the Radius area, and for poison: the Chebyshev radius around the target that is reached. 0 hits the target alone.</summary>
        public int Radius { get; }

        /// <summary>For damage: whether it reaches a radius around the target, the target's lane or the target's row.</summary>
        public AbilityArea Area { get; }

        public static AbilityEffect Damage(DamageType damageType, int amount, int radius = 0, AbilityArea area = AbilityArea.Radius)
        {
            RequirePositive(amount, nameof(amount));
            if (radius < 0 || (area != AbilityArea.Radius && radius != 0))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), "A radius goes with the Radius area only.");
            }

            return new AbilityEffect(AbilityEffectKind.Damage, damageType, amount, radius, area);
        }

        public static AbilityEffect Heal(int amount)
        {
            RequirePositive(amount, nameof(amount));
            return new AbilityEffect(AbilityEffectKind.Heal, DamageType.Physical, amount, 0, AbilityArea.Radius);
        }

        /// <summary>Gives each ally the ability reaches a shield that takes damage before HP and fades after <see cref="SimulationRules.SHIELD_TICKS"/>.</summary>
        public static AbilityEffect Shield(int amount)
        {
            RequirePositive(amount, nameof(amount));
            return new AbilityEffect(AbilityEffectKind.Shield, DamageType.Physical, amount, 0, AbilityArea.Radius);
        }

        /// <summary>Jumps next to the target. Only valid on abilities that target the enemy backline.</summary>
        public static AbilityEffect Leap()
        {
            return new AbilityEffect(AbilityEffectKind.Leap, DamageType.Physical, 0, 0, AbilityArea.Radius);
        }

        public static AbilityEffect Stun(int ticks)
        {
            RequirePositive(ticks, nameof(ticks));
            return new AbilityEffect(AbilityEffectKind.Stun, DamageType.Physical, ticks, 0, AbilityArea.Radius);
        }

        public static AbilityEffect Root(int ticks)
        {
            RequirePositive(ticks, nameof(ticks));
            return new AbilityEffect(AbilityEffectKind.Root, DamageType.Physical, ticks, 0, AbilityArea.Radius);
        }

        /// <summary>Halves the target's armor and magic resist for this many ticks. A second hex refreshes it; it never stacks.</summary>
        public static AbilityEffect Hex(int ticks)
        {
            RequirePositive(ticks, nameof(ticks));
            return new AbilityEffect(AbilityEffectKind.Hex, DamageType.Physical, ticks, 0, AbilityArea.Radius);
        }

        /// <summary>
        /// Poisons every enemy within the radius of the target: magic damage every <see cref="SimulationRules.POISON_PULSE_TICKS"/>
        /// for <see cref="SimulationRules.POISON_TICKS"/>, and half healing while it lasts. A new poison replaces the old one.
        /// </summary>
        public static AbilityEffect Poison(int amountPerPulse, int radius = 1)
        {
            RequirePositive(amountPerPulse, nameof(amountPerPulse));
            if (radius < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(radius));
            }

            return new AbilityEffect(AbilityEffectKind.Poison, DamageType.Magic, amountPerPulse, radius, AbilityArea.Radius);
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
