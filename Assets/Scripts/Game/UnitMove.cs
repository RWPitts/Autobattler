using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// A unit's move as set in the Inspector: an ability (name, targeting and effects) or a passive, as a promotion
    /// branch reshapes it. An empty move (no effects and no passive) means the branch keeps the unit's base move.
    /// </summary>
    [Serializable]
    public sealed class UnitMove
    {
        [SerializeField, Tooltip("Text key of the move's ability name in Text.csv. Unused when the effects list is empty.")]
        private string nameKey;

        [SerializeField, Tooltip("Who the ability is cast on. Heals and shields go with the ally targetings (MostHurtAlly, MostHurtBackRowAlly, MostHurtBackRowAndMostHurtAlly, SelfAndAdjacentAllies, SelfAndRowAllies, SelfAndLaneAllies), a leap with EnemyBackline or EnemyHealer, a swap with EnemyBackline, a summon or area damage and statuses around the caster with Self.")]
        private AbilityTargeting targeting;

        [SerializeField, Tooltip("What the ability does, in order. Leave empty for a passive move.")]
        private List<AbilityEffectEntry> effects = new List<AbilityEffectEntry>();

        [SerializeField, Tooltip("What else fills the mana so it casts at its next action: an enemy first comes next to it, or each new enemy does; the fight starts; an ally falls, or an ally next to it does; an enemy first stands in your back row; it first drops below half HP. Mana from fighting always works too.")]
        private AbilityTrigger trigger;

        [SerializeField, Tooltip("A second trigger that also fills the mana, on top of the first (FullMana for none): Blood Price keeps Blood Rite's ally-falls trigger and adds the first drop below half HP.")]
        private AbilityTrigger secondTrigger;

        [SerializeField, Tooltip("If the cast's target falls, the mana fills once so it casts again at once; that recast does not recast.")]
        private bool recastOnKill;

        [SerializeField, Tooltip("An extra rule on top of the effects. ShieldBreakStun: a shield it gave that breaks stuns the enemy that broke it. Quickening: allies it heals attack faster. ShieldImmunity: allies holding its shield are immune to the amount's set. ShieldThorns: they have Thorns. ShieldCharm: the first enemy to hit one is Charmed. ShieldCleanse: allies it shields are cleansed. OverhealSmite: a heal's overhealing hits the enemy nearest the healed ally. HoldOn: allies it heals can't drop below 1 HP for a while.")]
        private AbilityRider rider;

        [SerializeField, Min(0), Tooltip("The rider's number: ticks (20 ticks is 1 second) of ShieldBreakStun's stun, ShieldCharm's charm or HoldOn's window; for ShieldImmunity the immunity set as flags (Stun 1, Root 2, Freeze 4, Charm 8, Push 16, added up). Unused by the other riders.")]
        private int riderAmount;

        [SerializeField, Tooltip("Text key of the move's own one-line description in Text.csv, filled with its effects' amounts in order ({0}, {1}, ...). Empty builds the line from the effects.")]
        private string lineKey;

        [SerializeField, Tooltip("The passive the move gives instead of an ability, or None for an ability move.")]
        private UnitPassive passive;

        [SerializeField, Min(0), Tooltip("The passive's number at rank 1 (ranks scale it), for the passives that have one.")]
        private int passiveAmount;

        public UnitPassive Passive => passive;
        public int PassiveAmount => passiveAmount;

        /// <summary>True when nothing is set, so the unit keeps its base move.</summary>
        public bool IsEmpty => (effects == null || effects.Count == 0) && passive == UnitPassive.None;

        /// <summary>The simulation ability, or null for a passive move.</summary>
        public AbilityDefinition ToAbility()
        {
            AbilityDefinition ability = BuildAbility(nameKey, targeting, effects);
            return ability?.WithTrigger(trigger).WithSecondTrigger(secondTrigger).WithRecastOnKill(recastOnKill).WithRider(rider, riderAmount).WithLineKey(lineKey);
        }

        /// <summary>An ability from Inspector fields, or null when there are no effects. Shared with the unit's base move.</summary>
        internal static AbilityDefinition BuildAbility(string nameKey, AbilityTargeting targeting, List<AbilityEffectEntry> effects)
        {
            if (effects == null || effects.Count == 0)
            {
                return null;
            }

            var built = new AbilityEffect[effects.Count];
            for (int i = 0; i < built.Length; i++)
            {
                built[i] = effects[i].ToEffect();
            }

            return new AbilityDefinition(nameKey, targeting, built);
        }
    }
}
