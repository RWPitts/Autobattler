using System;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One building block of a unit's ability, as set in the Inspector. It converts to a simulation <see cref="AbilityEffect"/>.</summary>
    [Serializable]
    public struct AbilityEffectEntry
    {
        [SerializeField, Tooltip("What the effect does: damage, heal, leap, stun or root.")]
        private AbilityEffectKind kind;

        [SerializeField, Tooltip("Damage only: physical damage is cut by armor, magic damage by magic resist.")]
        private DamageType damageType;

        [SerializeField, Min(0), Tooltip("Damage or healing at 1 star (stars scale it), or the duration in ticks for stun and root (20 ticks is 1 second). A leap ignores it.")]
        private int amount;

        [SerializeField, Min(0), Tooltip("Damage only: how many cells around the target are hit too. 0 hits the target alone.")]
        private int radius;

        public AbilityEffect ToEffect()
        {
            switch (kind)
            {
                case AbilityEffectKind.Damage:
                    return AbilityEffect.Damage(damageType, amount, radius);
                case AbilityEffectKind.Heal:
                    return AbilityEffect.Heal(amount);
                case AbilityEffectKind.Leap:
                    return AbilityEffect.Leap();
                case AbilityEffectKind.Stun:
                    return AbilityEffect.Stun(amount);
                case AbilityEffectKind.Root:
                    return AbilityEffect.Root(amount);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown ability effect kind.");
            }
        }
    }
}
