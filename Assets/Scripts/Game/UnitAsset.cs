using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// One kind of unit as data: its name, class, origin, first Act, rank-1 stats, move, 2 promotion branches and body
    /// sprite. <see cref="ToDefinition(MoveForm)"/> turns it into what the simulation fights with.
    /// </summary>
    [CreateAssetMenu(fileName = "Unit", menuName = "Autobattler/Unit")]
    public sealed class UnitAsset : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Text key of the unit's name in Text.csv. Show it with GameText.Get(NameKey).")]
        private string nameKey;

        [SerializeField, Tooltip("The unit's class, for the class traits. Its number is the simulation's class id.")]
        private UnitClass unitClass;

        [SerializeField, Tooltip("The unit's origin, for the origin traits. None for monsters and summons.")]
        private UnitOrigin origin;

        [SerializeField, Range(1, RunRules.ACT_COUNT), Tooltip("The first Act (1 to 9) whose unit pool has this unit; it stays in the pool of every later Act. Monsters and summons stay at 1.")]
        private int firstAct = 1;

        [SerializeField, Tooltip("The sprite drawn for the unit. Temp_ shapes stand in until real art arrives.")]
        private Sprite bodySprite;

        [SerializeField, Tooltip("The animated character prefab shown on the battle board.")]
        private GameObject characterPrefab;

        [SerializeField, Min(0.1f), Tooltip("The character prefab's size on the board, as a multiple of its own scale (1 for the heroes; bigger art is shrunk to match them).")]
        private float characterScale = 1f;

        [SerializeField, Tooltip("Tick when the character prefab's art looks left (the monster pack's art does); the board then turns it so it still faces its foes.")]
        private bool characterFacesLeft;

        [SerializeField, Tooltip("Uses a wider, fainter ground shadow for a hovering character.")]
        private bool floatsAboveGround;

        [SerializeField, Tooltip("Name of the animated equipment renderer whose sprite changes on promotion.")]
        private string promotionPartName;

        [SerializeField, Tooltip("Replacement equipment for the first promotion branch.")]
        private Sprite firstPromotionSprite;

        [SerializeField, Tooltip("Replacement equipment for the second promotion branch.")]
        private Sprite secondPromotionSprite;

        [SerializeField, Tooltip("The still portrait used in shop cards, bench slots and other UI icons.")]
        private Sprite portraitSprite;

        [Header("Stats at rank 1")]
        [SerializeField, Min(1), Tooltip("Hit points. Ranks scale this.")]
        private int maxHp = 300;

        [SerializeField, Min(1), Tooltip("Damage of one basic attack. Ranks scale this.")]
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

        [Header("Promotions")]
        [SerializeField, Tooltip("Branch A: answers a threat. Picked at level 5, it replaces the move above; empty keeps the base move.")]
        private UnitPromotion firstPromotion = new UnitPromotion();

        [SerializeField, Tooltip("Branch B: leans into one of the player's own formations. Picked at level 5, it replaces the move above; empty keeps the base move.")]
        private UnitPromotion secondPromotion = new UnitPromotion();

        [Header("Looks")]
        [SerializeField, Tooltip("The names of the library effects the unit's attacks and ability show. Empty entries show nothing (a ranged unit then keeps the arrow).")]
        private UnitEffects effects;

        public string NameKey => nameKey;
        public UnitClass UnitClass => unitClass;
        public UnitOrigin Origin => origin;

        /// <summary>Text key of the origin's name in Text.csv; empty for none.</summary>
        public string OriginNameKey => origin == UnitOrigin.None ? string.Empty : "origin." + origin.ToString().ToLowerInvariant() + ".name";
        public int FirstAct => firstAct;
        public Sprite BodySprite => bodySprite;
        public CharacterLook Character => CharacterFor(PickOption.None);

        public CharacterLook CharacterFor(PickOption branch)
        {
            Sprite promotionSprite = branch switch
            {
                PickOption.First => firstPromotionSprite,
                PickOption.Second => secondPromotionSprite,
                _ => null
            };
            return new CharacterLook(characterPrefab, characterScale, characterFacesLeft, floatsAboveGround, promotionPartName, promotionSprite);
        }
        public Sprite PortraitSprite => portraitSprite != null ? portraitSprite : bodySprite;

        /// <summary>The tint for this unit's UI icon: a character portrait shows in its own colours, a plain shape takes the team colour.</summary>
        public Color IconTint(Color teamColor) => portraitSprite != null ? Color.white : teamColor;
        public UnitEffects Effects => effects;
        public UnitPromotion FirstPromotion => firstPromotion;
        public UnitPromotion SecondPromotion => secondPromotion;

        /// <summary>The promotion of a branch, or null for None.</summary>
        public UnitPromotion PromotionOf(PickOption branch)
        {
            return branch == PickOption.First ? firstPromotion : branch == PickOption.Second ? secondPromotion : null;
        }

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

        /// <summary>The simulation's view of this unit with its base move. Its Name is the name text key, not the shown text.</summary>
        public UnitDefinition ToDefinition()
        {
            return ToDefinition(MoveForm.Base);
        }

        /// <summary>
        /// The simulation's view of this unit with the move of a promotion form: every stat stays, only the ability and
        /// passive change. A branch gives its move and an upgraded branch its upgrade's move; an empty move falls back to
        /// the one before it (an upgrade to the branch's move, the branch's move to the base move).
        /// </summary>
        public UnitDefinition ToDefinition(MoveForm form)
        {
            UnitMove move = MoveOf(form);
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
                move != null ? move.ToAbility() : UnitMove.BuildAbility(abilityNameKey, abilityTargeting, abilityEffects),
                move != null ? move.Passive : passive,
                move != null ? move.PassiveAmount : passiveAmount,
                origin);
        }

        /// <summary>The promoted move the form fights with, or null for the base move.</summary>
        private UnitMove MoveOf(MoveForm form)
        {
            UnitPromotion promotion = PromotionOf(form.Branch);
            if (promotion == null)
            {
                return null;
            }

            UnitMove upgraded = promotion.UpgradeOf(form.Upgrade);
            if (upgraded != null && !upgraded.IsEmpty)
            {
                return upgraded;
            }

            return promotion.Move != null && !promotion.Move.IsEmpty ? promotion.Move : null;
        }
    }
}
