using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The rank 1 stats of one kind of unit. Intervals and cooldowns are in ticks, armor and magic resist reduce
    /// damage as damage * 100 / (100 + resist), and classId names the unit's class rule and origin its origin trait (see <see cref="TraitCounts"/>).
    /// </summary>
    public sealed class UnitDefinition
    {
        /// <summary>The class id of a unit with no class: it has no class rule.</summary>
        public const int NO_CLASS = -1;

        public UnitDefinition(
            string name,
            int maxHp,
            int attackDamage,
            DamageType attackDamageType = DamageType.Physical,
            int armor = 0,
            int magicResist = 0,
            int attackRange = SimulationRules.DEFAULT_ATTACK_RANGE,
            int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL,
            int moveInterval = SimulationRules.DEFAULT_MOVE_INTERVAL,
            int critEvery = SimulationRules.DEFAULT_CRIT_EVERY,
            int maxMana = SimulationRules.DEFAULT_MAX_MANA,
            int classId = NO_CLASS,
            AbilityDefinition ability = null,
            UnitPassive passive = UnitPassive.None,
            int passiveAmount = 0,
            UnitOrigin origin = UnitOrigin.None)
        {
            RequireAtLeast(maxHp, 1, nameof(maxHp));
            RequireAtLeast(attackDamage, 1, nameof(attackDamage));
            RequireAtLeast(armor, 0, nameof(armor));
            RequireAtLeast(magicResist, 0, nameof(magicResist));
            RequireAtLeast(attackRange, 1, nameof(attackRange));
            RequireAtLeast(attackInterval, 1, nameof(attackInterval));
            RequireAtLeast(moveInterval, 1, nameof(moveInterval));
            RequireAtLeast(critEvery, 0, nameof(critEvery));
            RequireAtLeast(maxMana, 0, nameof(maxMana));
            RequireAtLeast(classId, NO_CLASS, nameof(classId));
            RequireAtLeast(passiveAmount, 0, nameof(passiveAmount));
            if (classId >= SimulationRules.MAX_CLASSES)
            {
                throw new ArgumentOutOfRangeException(nameof(classId));
            }

            Name = name;
            MaxHp = maxHp;
            AttackDamage = attackDamage;
            AttackDamageType = attackDamageType;
            Armor = armor;
            MagicResist = magicResist;
            AttackRange = attackRange;
            AttackInterval = attackInterval;
            MoveInterval = moveInterval;
            CritEvery = critEvery;
            MaxMana = maxMana;
            ClassId = classId;
            Ability = ability;
            Passive = passive;
            PassiveAmount = passiveAmount;
            Origin = origin;
        }

        public string Name { get; }
        public int MaxHp { get; }
        public int AttackDamage { get; }
        public DamageType AttackDamageType { get; }
        public int Armor { get; }
        public int MagicResist { get; }

        /// <summary>Chebyshev range in cells: 1 is melee and also reaches diagonal neighbours.</summary>
        public int AttackRange { get; }

        /// <summary>Ticks between basic attacks (20 is one per second).</summary>
        public int AttackInterval { get; }

        /// <summary>Ticks between one-cell steps.</summary>
        public int MoveInterval { get; }

        /// <summary>Every Nth basic attack crits; 0 means never.</summary>
        public int CritEvery { get; }

        /// <summary>Mana needed to cast. A unit without an ability never gathers mana.</summary>
        public int MaxMana { get; }

        /// <summary>The unit's class for its class rule, or <see cref="NO_CLASS"/>.</summary>
        public int ClassId { get; }

        public UnitOrigin Origin { get; }

        public AbilityDefinition Ability { get; }
        public UnitPassive Passive { get; }

        /// <summary>
        /// The passive's number at rank 1, scaled by rank like an ability amount: the damage Thorns returns per hit,
        /// or the HP Death Ward heals on top of its 1 HP. The other passives have no number.
        /// </summary>
        public int PassiveAmount { get; }

        private static void RequireAtLeast(int value, int minimum, string name)
        {
            if (value < minimum)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }
    }
}
