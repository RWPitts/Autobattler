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
        Shield
    }

    /// <summary>One building block of an ability. Build them with the static methods.</summary>
    public readonly struct AbilityEffect
    {
        private AbilityEffect(AbilityEffectKind kind, DamageType damageType, int amount, int radius)
        {
            Kind = kind;
            DamageType = damageType;
            Amount = amount;
            Radius = radius;
        }

        public AbilityEffectKind Kind { get; }
        public DamageType DamageType { get; }

        /// <summary>
        /// Damage, healing or shield strength for those effects, as the rank 1 amount (the caster's rank scales it like
        /// attack damage), and the duration in ticks for stun and root (which ranks do not scale).
        /// </summary>
        public int Amount { get; }

        /// <summary>For damage: the Chebyshev radius around the target that is hit. 0 hits the target alone.</summary>
        public int Radius { get; }

        public static AbilityEffect Damage(DamageType damageType, int amount, int radius = 0)
        {
            RequirePositive(amount, nameof(amount));
            if (radius < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(radius));
            }

            return new AbilityEffect(AbilityEffectKind.Damage, damageType, amount, radius);
        }

        public static AbilityEffect Heal(int amount)
        {
            RequirePositive(amount, nameof(amount));
            return new AbilityEffect(AbilityEffectKind.Heal, DamageType.Physical, amount, 0);
        }

        /// <summary>Gives each ally the ability reaches a shield that takes damage before HP and fades after <see cref="SimulationRules.SHIELD_TICKS"/>.</summary>
        public static AbilityEffect Shield(int amount)
        {
            RequirePositive(amount, nameof(amount));
            return new AbilityEffect(AbilityEffectKind.Shield, DamageType.Physical, amount, 0);
        }

        /// <summary>Jumps next to the target. Only valid on abilities that target the enemy backline.</summary>
        public static AbilityEffect Leap()
        {
            return new AbilityEffect(AbilityEffectKind.Leap, DamageType.Physical, 0, 0);
        }

        public static AbilityEffect Stun(int ticks)
        {
            RequirePositive(ticks, nameof(ticks));
            return new AbilityEffect(AbilityEffectKind.Stun, DamageType.Physical, ticks, 0);
        }

        public static AbilityEffect Root(int ticks)
        {
            RequirePositive(ticks, nameof(ticks));
            return new AbilityEffect(AbilityEffectKind.Root, DamageType.Physical, ticks, 0);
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
