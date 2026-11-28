using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>Who an ability is cast on.</summary>
    public enum AbilityTargeting
    {
        /// <summary>The unit's current attack target, which must be within attack range.</summary>
        CurrentTarget,

        /// <summary>The living ally (the caster included) with the lowest HP fraction that is missing some HP.</summary>
        MostHurtAlly,

        /// <summary>The enemy in the back-most row, lowest column on ties, at any distance.</summary>
        EnemyBackline,

        /// <summary>The caster and every living ally next to it (Chebyshev distance 1, diagonals included).</summary>
        SelfAndAdjacentAllies,

        /// <summary>The caster itself, with no enemy needed in range (a summon).</summary>
        Self,

        /// <summary>The enemy healer (a unit whose ability heals or shields), at any distance, the back-most first; with none, the enemy backline.</summary>
        EnemyHealer,

        /// <summary>The nearest living enemy in the caster's own lane (column), at any distance; with none, no cast.</summary>
        EnemyOwnLane
    }

    /// <summary>
    /// A named list of effects cast on one target. Healing and shields go with the ally targetings, a summon with Self;
    /// everything else is hostile. A promoted move adds its trigger, recast and line with the <c>With</c> copy methods.
    /// </summary>
    public sealed class AbilityDefinition
    {
        private readonly AbilityEffect[] effects;

        public AbilityDefinition(string name, AbilityTargeting targeting, params AbilityEffect[] effects)
        {
            if (effects == null || effects.Length == 0)
            {
                throw new ArgumentException("An ability needs at least one effect.", nameof(effects));
            }

            Name = name;
            Targeting = targeting;
            this.effects = (AbilityEffect[])effects.Clone();

            foreach (AbilityEffect effect in this.effects)
            {
                ValidateEffect(effect);
                HasLeap |= effect.Kind == AbilityEffectKind.Leap;
                HasSwap |= effect.Kind == AbilityEffectKind.Swap;
            }
        }

        public string Name { get; }
        public AbilityTargeting Targeting { get; }
        public bool HasLeap { get; }
        public bool HasSwap { get; }
        public IReadOnlyList<AbilityEffect> Effects => effects;

        /// <summary>What else fills the caster's mana, besides fighting.</summary>
        public AbilityTrigger Trigger { get; private set; }

        /// <summary>If the cast's target falls, the caster's mana fills once so it casts again; that recast does not recast.</summary>
        public bool RecastOnKill { get; private set; }

        /// <summary>Text key of the move's own one-line description, filled with its effects' amounts in order; null to build it from the effects.</summary>
        public string LineKey { get; private set; }

        public AbilityDefinition WithTrigger(AbilityTrigger trigger)
        {
            AbilityDefinition copy = Copy();
            copy.Trigger = trigger;
            return copy;
        }

        public AbilityDefinition WithRecastOnKill(bool recastOnKill)
        {
            AbilityDefinition copy = Copy();
            copy.RecastOnKill = recastOnKill;
            return copy;
        }

        public AbilityDefinition WithLineKey(string lineKey)
        {
            AbilityDefinition copy = Copy();
            copy.LineKey = string.IsNullOrEmpty(lineKey) ? null : lineKey;
            return copy;
        }

        private AbilityDefinition Copy()
        {
            return new AbilityDefinition(Name, Targeting, effects) { Trigger = Trigger, RecastOnKill = RecastOnKill, LineKey = LineKey };
        }

        private void ValidateEffect(AbilityEffect effect)
        {
            bool helpsAllies = effect.Kind == AbilityEffectKind.Heal || effect.Kind == AbilityEffectKind.Shield;
            bool targetsAllies = Targeting == AbilityTargeting.MostHurtAlly || Targeting == AbilityTargeting.SelfAndAdjacentAllies;
            if (helpsAllies != targetsAllies)
            {
                throw new ArgumentException("Heal and shield effects go with the ally targetings (MostHurtAlly, SelfAndAdjacentAllies), and nothing else does.");
            }

            if ((effect.Kind == AbilityEffectKind.Summon) != (Targeting == AbilityTargeting.Self))
            {
                throw new ArgumentException("A summon goes with Self targeting, and nothing else does.");
            }

            if (effect.Kind == AbilityEffectKind.Leap && Targeting != AbilityTargeting.EnemyBackline && Targeting != AbilityTargeting.EnemyHealer)
            {
                throw new ArgumentException("A leap needs EnemyBackline or EnemyHealer targeting.");
            }

            if (effect.Kind == AbilityEffectKind.Swap && Targeting != AbilityTargeting.EnemyBackline)
            {
                throw new ArgumentException("A swap needs EnemyBackline targeting.");
            }
        }
    }
}
