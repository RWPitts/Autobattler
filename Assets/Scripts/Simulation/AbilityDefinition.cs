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

        /// <summary>The nearest living enemy in the caster's own lane (column), at any distance; with none, the current target if it is within attack range.</summary>
        EnemyOwnLane,

        /// <summary>The caster and every living ally in its row.</summary>
        SelfAndRowAllies,

        /// <summary>The caster and every living ally in its lane (column).</summary>
        SelfAndLaneAllies,

        /// <summary>The most-hurt ally in the caster's team's back row; with none hurt there, the most-hurt ally anywhere.</summary>
        MostHurtBackRowAlly,

        /// <summary>The enemy whose move hits an area, at any distance, the back-most first; with none, the enemy backline.</summary>
        EnemyAreaCaster,

        /// <summary>
        /// Two allies: the one <see cref="MostHurtBackRowAlly"/> picks, and the most-hurt ally anywhere; one ally when they are
        /// the same unit. New values go at the end: unit assets store the number.
        /// </summary>
        MostHurtBackRowAndMostHurtAlly
    }

    /// <summary>
    /// A named list of effects cast on one target. Healing and shields go with the ally targetings; a summon, and hostile
    /// effects that reach an area around the caster, go with Self; everything else is hostile. A promoted move adds its
    /// trigger, recast, rider and line with the <c>With</c> copy methods.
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

        /// <summary>An extra rule the move carries; <see cref="RiderAmount"/> is its number (ticks of stun for <see cref="AbilityRider.ShieldBreakStun"/>).</summary>
        public AbilityRider Rider { get; private set; }

        public int RiderAmount { get; private set; }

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

        public AbilityDefinition WithRider(AbilityRider rider, int amount)
        {
            if (rider == AbilityRider.ShieldBreakStun && amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "A shield-break stun needs its ticks.");
            }

            AbilityDefinition copy = Copy();
            copy.Rider = rider;
            copy.RiderAmount = rider == AbilityRider.None ? 0 : amount;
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
            return new AbilityDefinition(Name, Targeting, effects) { Trigger = Trigger, RecastOnKill = RecastOnKill, Rider = Rider, RiderAmount = RiderAmount, LineKey = LineKey };
        }

        /// <summary>True for the targetings that pick allies, which heals and shields need.</summary>
        public static bool TargetsAllies(AbilityTargeting targeting)
        {
            return targeting == AbilityTargeting.MostHurtAlly || targeting == AbilityTargeting.SelfAndAdjacentAllies
                   || targeting == AbilityTargeting.SelfAndRowAllies || targeting == AbilityTargeting.SelfAndLaneAllies
                   || targeting == AbilityTargeting.MostHurtBackRowAlly || targeting == AbilityTargeting.MostHurtBackRowAndMostHurtAlly;
        }

        /// <summary>True if the effect is damage, stun, root, hex or poison that reaches more than the unit it is cast on: a lane, a row or a radius above 0.</summary>
        public static bool HitsArea(AbilityEffect effect)
        {
            switch (effect.Kind)
            {
                case AbilityEffectKind.Damage:
                case AbilityEffectKind.Stun:
                case AbilityEffectKind.Root:
                case AbilityEffectKind.Hex:
                case AbilityEffectKind.Poison:
                    return effect.Area != AbilityArea.Radius || effect.Radius > 0;
                default:
                    return false;
            }
        }

        private void ValidateEffect(AbilityEffect effect)
        {
            bool helpsAllies = effect.Kind == AbilityEffectKind.Heal || effect.Kind == AbilityEffectKind.Shield;
            if (helpsAllies != TargetsAllies(Targeting))
            {
                throw new ArgumentException("Heal and shield effects go with the ally targetings, and nothing else does.");
            }

            bool picksOneAlly = Targeting == AbilityTargeting.MostHurtAlly || Targeting == AbilityTargeting.MostHurtBackRowAlly;
            if (helpsAllies && effect.Radius > 0 && !picksOneAlly)
            {
                throw new ArgumentException("A heal or shield radius goes with MostHurtAlly or MostHurtBackRowAlly targeting.");
            }

            if (effect.Kind == AbilityEffectKind.Summon && Targeting != AbilityTargeting.Self)
            {
                throw new ArgumentException("A summon goes with Self targeting.");
            }

            if (Targeting == AbilityTargeting.Self && effect.Kind != AbilityEffectKind.Summon && !HitsArea(effect))
            {
                throw new ArgumentException("Self targeting goes with a summon, or with damage, stun, root, hex or poison that reaches an area around the caster.");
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
