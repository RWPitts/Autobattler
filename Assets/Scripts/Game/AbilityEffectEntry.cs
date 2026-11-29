using System;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One building block of a unit's ability, as set in the Inspector. It converts to a simulation <see cref="AbilityEffect"/>.</summary>
    [Serializable]
    public struct AbilityEffectEntry
    {
        [SerializeField, Tooltip("What the effect does: damage, heal, leap, stun, root, shield, hex (halves the target's armor and magic resist) or poison (damage over 4 s around the target) or summon (grows the unit named below in the empty cell in front of the caster) or swap (trades cells with the target).")]
        private AbilityEffectKind kind;

        [SerializeField, Tooltip("Damage only: physical damage is cut by armor, magic damage by magic resist.")]
        private DamageType damageType;

        [SerializeField, Min(0), Tooltip("Damage, healing, shield or poison-pulse strength at rank 1 (ranks scale it), or the duration in ticks for stun, root and hex (20 ticks is 1 second). A leap and a swap ignore it.")]
        private int amount;

        [SerializeField, Min(0), Tooltip("Damage, stun, root, hex and poison with the Radius area: how many cells around the target are reached too. Heal and shield cast on one ally: how many cells around that ally are reached too. 0 reaches the target alone.")]
        private int radius;

        [SerializeField, Tooltip("Damage, stun, root, hex and poison: Radius reaches the cells around the target, Lane every enemy in the target's column, Row every enemy in the target's row.")]
        private AbilityArea area;

        [SerializeField, Tooltip("Summon only: the unit that grows (a treant). It is a battle-only unit asset, kept out of the unit catalog; the caster's rank scales its HP and damage.")]
        private UnitAsset summonedUnit;

        /// <summary>The unit a summon grows, or null for any other effect.</summary>
        public UnitAsset SummonedUnit => kind == AbilityEffectKind.Summon ? summonedUnit : null;

        public AbilityEffect ToEffect()
        {
            switch (kind)
            {
                case AbilityEffectKind.Damage:
                    return AbilityEffect.Damage(damageType, amount, radius, area);
                case AbilityEffectKind.Heal:
                    return AbilityEffect.Heal(amount, radius);
                case AbilityEffectKind.Leap:
                    return AbilityEffect.Leap();
                case AbilityEffectKind.Stun:
                    return AbilityEffect.Stun(amount, radius, area);
                case AbilityEffectKind.Root:
                    return AbilityEffect.Root(amount, radius, area);
                case AbilityEffectKind.Shield:
                    return AbilityEffect.Shield(amount, radius);
                case AbilityEffectKind.Hex:
                    return AbilityEffect.Hex(amount, radius, area);
                case AbilityEffectKind.Poison:
                    return AbilityEffect.Poison(amount, radius, area);
                case AbilityEffectKind.Summon:
                    return AbilityEffect.Summon(summonedUnit.ToDefinition());
                case AbilityEffectKind.Swap:
                    return AbilityEffect.Swap();
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown ability effect kind.");
            }
        }
    }
}
