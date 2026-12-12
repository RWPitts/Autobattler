using System;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One building block of a unit's ability, as set in the Inspector. It converts to a simulation <see cref="AbilityEffect"/>.</summary>
    [Serializable]
    public struct AbilityEffectEntry
    {
        [SerializeField, Tooltip("What the effect does: damage, heal, leap, stun, root, shield, hex (halves the target's armor and magic resist) or poison (damage over 4 s around the target) or summon (grows the unit named below in the empty cell in front of the caster) or swap (trades cells with the target); push (moves enemies back, or forward for a negative amount), charm (can't attack or cast), chill (attacks slower), burn (Emberborn Burning), drain mana (empties it), arc (magic damage from the last enemy hit to the nearest enemy in the next lane), lifesteal (the caster heals a percent of the move's damage) mana block (gains no mana), cleanse (frees each ally the move heals of one stun, freeze, root or poison), burn cell (sets the target's cell on fire) or attack speed per hit (the caster attacks faster for each enemy the move's damage reached).")]
        private AbilityEffectKind kind;

        [SerializeField, Tooltip("Damage only: physical damage is cut by armor, magic damage by magic resist.")]
        private DamageType damageType;

        [SerializeField, Tooltip("Damage, healing, shield, poison-pulse or arc strength at rank 1 (ranks scale it); the duration in ticks for stun, root, hex, charm, chill and mana block (20 ticks is 1 second); the cells of a push (negative pulls forward); the percent a lifesteal heals; the percent faster per enemy of an attack speed per hit. A leap, swap, burn, mana drain, cleanse and burn cell ignore it.")]
        private int amount;

        [SerializeField, Min(0), Tooltip("Area effects with the Radius area: how many cells around the target are reached too; with AroundCaster, around the caster (at least 1). Heal, shield and cleanse cast on one ally (or on the caster with Self): how many cells around it are reached too. 0 reaches the target alone.")]
        private int radius;

        [SerializeField, Tooltip("Area effects (damage, stun, root, hex, poison, push, charm, chill, burn, drain mana, mana block): Radius reaches the cells around the target, Lane every enemy in the target's column, Row every enemy in the target's row, AroundCaster the cells around the caster.")]
        private AbilityArea area;

        [SerializeField, Min(0), Tooltip("Chill only: ticks it waits after the cast before it lands (20 ticks is 1 second), such as a root's duration so the chill follows the root.")]
        private int delay;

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
                case AbilityEffectKind.Push:
                    return AbilityEffect.Push(amount, radius, area);
                case AbilityEffectKind.Charm:
                    return AbilityEffect.Charm(amount, radius, area);
                case AbilityEffectKind.Chill:
                    return AbilityEffect.Chill(amount, radius, area, delay);
                case AbilityEffectKind.Burn:
                    return AbilityEffect.Burn(radius, area);
                case AbilityEffectKind.DrainMana:
                    return AbilityEffect.DrainMana(radius, area);
                case AbilityEffectKind.Arc:
                    return AbilityEffect.Arc(amount);
                case AbilityEffectKind.Lifesteal:
                    return AbilityEffect.Lifesteal(amount);
                case AbilityEffectKind.ManaBlock:
                    return AbilityEffect.ManaBlock(amount, radius, area);
                case AbilityEffectKind.Cleanse:
                    return AbilityEffect.Cleanse(radius);
                case AbilityEffectKind.BurnCell:
                    return AbilityEffect.BurnCell();
                case AbilityEffectKind.AttackSpeedPerHit:
                    return AbilityEffect.AttackSpeedPerHit(amount);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown ability effect kind.");
            }
        }
    }
}
