using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The looks of one unit's attacks, each a name in the <see cref="EffectLibrary"/> (empty for none). The attack
    /// effect and the ability's projectile are the delivery: a melee unit's plays on its target as it swings, a ranged
    /// unit's flies to the target (empty keeps the arrow). The two impacts play where the blow lands.
    /// </summary>
    [Serializable]
    public struct UnitEffects
    {
        [SerializeField, Tooltip("Basic attack. Melee: plays on the target as the unit swings (a slash or a stab). Ranged: flies from the unit to the target (empty keeps the arrow).")]
        private string attackEffect;

        [SerializeField, Tooltip("Basic attack. Plays on the target when the hit lands.")]
        private string attackImpact;

        [SerializeField, Tooltip("Ability. Plays on the unit itself when it casts, or at the takeoff of a leap.")]
        private string abilityCast;

        [SerializeField, Tooltip("Ability. A ranged unit's shot, flying from the unit to its target (empty keeps the arrow); a melee unit's swing, played on the target as it strikes. Heals and leaps use neither.")]
        private string abilityProjectile;

        [SerializeField, Tooltip("Ability. Plays once on the target when the ability lands, or where a leap lands. An area ability's picture scales with its radius.")]
        private string abilityImpact;

        public string AttackEffect => attackEffect;
        public string AttackImpact => attackImpact;
        public string AbilityCast => abilityCast;
        public string AbilityProjectile => abilityProjectile;
        public string AbilityImpact => abilityImpact;

        /// <summary>Every name this unit asks for, empty ones included.</summary>
        public string[] AllNames()
        {
            return new[] { attackEffect, attackImpact, abilityCast, abilityProjectile, abilityImpact };
        }
    }
}
