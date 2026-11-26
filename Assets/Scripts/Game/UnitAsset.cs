using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// One kind of unit as data: its name, class, origin, cost, 1-star stats, ability and body sprite.
    /// <see cref="ToDefinition"/> turns it into what the simulation fights with.
    /// </summary>
    [CreateAssetMenu(fileName = "Unit", menuName = "Autobattler/Unit")]
    public sealed class UnitAsset : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Text key of the unit's name in Text.csv. Show it with GameText.Get(NameKey).")]
        private string nameKey;

        [SerializeField, Tooltip("The unit's class. Its number is the class index of the counter table.")]
        private UnitClass unitClass;

        [SerializeField, Tooltip("Text key of the unit's origin name in Text.csv. Leave empty for none: origins are not designed yet.")]
        private string originKey;

        [SerializeField, Range(1, RunRules.PRICE_TIERS), Tooltip("Shop price in gold, and the gold a one-star copy sells for.")]
        private int cost = 1;

        [SerializeField, Tooltip("The sprite drawn for the unit. Temp_ shapes stand in until real art arrives.")]
        private Sprite bodySprite;

        [SerializeField, Tooltip("The animated character prefab shown on the battle board.")]
        private GameObject characterPrefab;

        [SerializeField, Tooltip("The still portrait used in shop cards, bench slots and other UI icons.")]
        private Sprite portraitSprite;

        [Header("Stats at 1 star")]
        [SerializeField, Min(1), Tooltip("Hit points. Stars scale this.")]
        private int maxHp = 300;

        [SerializeField, Min(1), Tooltip("Damage of one basic attack. Stars scale this.")]
        private int attackDamage = 20;

        [SerializeField, Tooltip("Physical damage is cut by the target's armor, magic damage by its magic resist.")]
        private DamageType attackDamageType;

        [SerializeField, Min(0), Tooltip("Reduces physical damage taken: damage x 100 / (100 + armor).")]
        private int armor;

        [SerializeField, Min(0), Tooltip("Reduces magic damage taken: damage x 100 / (100 + magic resist).")]
        private int magicResist;

        [SerializeField, Min(1), Tooltip("Attack reach in cells. 1 is melee and also reaches diagonal neighbours.")]
        private int attackRange = 1;

        [SerializeField, Min(1), Tooltip("Ticks between basic attacks (20 ticks is 1 second).")]
        private int attackInterval = 20;

        [SerializeField, Min(1), Tooltip("Ticks between one-cell steps (20 ticks is 1 second).")]
        private int moveInterval = 10;

        [SerializeField, Min(0), Tooltip("Every Nth basic attack is a crit. 0 means never.")]
        private int critEvery = 4;

        [SerializeField, Min(0), Tooltip("Mana needed to cast the ability. A unit with no ability never gathers mana.")]
        private int maxMana = 100;

        [Header("Passive")]
        [SerializeField, Tooltip("A rule the unit carries all fight long, with no mana: Backstab doubles its basic attacks against a target that is attacking someone else, Guard takes half the damage aimed at the ally behind it, Death Ward saves the first ally that would fall, Thorns hurts melee attackers, Rage speeds it up below half HP, Deadeye shoots the weakest enemy, Rime Burst freezes adjacent foes, Flank charges down an edge lane at the start of the fight, Pickpocket steals gold with each killing blow. None for most units.")]
        private UnitPassive passive;

        [SerializeField, Min(0), Tooltip("The passive's number at rank 1 (ranks scale it): the damage Thorns returns per hit, or the HP Death Ward heals on top of 1 HP. The other passives have no number.")]
        private int passiveAmount;

        [Header("Ability")]
        [SerializeField, Tooltip("Text key of the ability's name in Text.csv. Unused when the effects list is empty.")]
        private string abilityNameKey;

        [SerializeField, Tooltip("Who the ability is cast on. Heals and shields go with MostHurtAlly or SelfAndAdjacentAllies, a leap with EnemyBackline, a summon with Self.")]
        private AbilityTargeting abilityTargeting;

        [SerializeField, Tooltip("What the ability does, in order. Leave empty for a unit with no ability.")]
        private List<AbilityEffectEntry> abilityEffects = new List<AbilityEffectEntry>();

        [Header("Looks")]
        [SerializeField, Tooltip("The names of the library effects the unit's attacks and ability show. Empty entries show nothing (a ranged unit then keeps the arrow).")]
        private UnitEffects effects;

        public string NameKey => nameKey;
        public UnitClass UnitClass => unitClass;
        public string OriginKey => originKey;
        public int Cost => cost;
        public Sprite BodySprite => bodySprite;
        public GameObject CharacterPrefab => characterPrefab;
        public Sprite PortraitSprite => portraitSprite != null ? portraitSprite : bodySprite;

        /// <summary>The tint for this unit's UI icon: a character portrait shows in its own colours, a plain shape takes the team colour.</summary>
        public Color IconTint(Color teamColor) => portraitSprite != null ? Color.white : teamColor;
        public UnitEffects Effects => effects;

        /// <summary>The battle-only unit this unit's ability grows (a Grove Keeper's treant), or null.</summary>
        public UnitAsset SummonedUnit
        {
            get
            {
                foreach (AbilityEffectEntry entry in abilityEffects)
                {
                    if (entry.SummonedUnit != null)
                    {
                        return entry.SummonedUnit;
                    }
                }

                return null;
            }
        }

        /// <summary>The simulation's view of this unit. Its Name is the name text key, not the shown text.</summary>
        public UnitDefinition ToDefinition()
        {
            return new UnitDefinition(
                nameKey,
                maxHp,
                attackDamage,
                attackDamageType,
                armor,
                magicResist,
                attackRange,
                attackInterval,
                moveInterval,
                critEvery,
                maxMana,
                (int)unitClass,
                BuildAbility(),
                passive,
                passiveAmount);
        }

        private AbilityDefinition BuildAbility()
        {
            if (abilityEffects == null || abilityEffects.Count == 0)
            {
                return null;
            }

            var effects = new AbilityEffect[abilityEffects.Count];
            for (int i = 0; i < effects.Length; i++)
            {
                effects[i] = abilityEffects[i].ToEffect();
            }

            return new AbilityDefinition(abilityNameKey, abilityTargeting, effects);
        }
    }
}
