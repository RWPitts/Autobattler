using System;

namespace Autobattler.Simulation
{
    /// <summary>The live state of one unit during a fight.</summary>
    internal sealed class BattleUnit
    {
        public BattleUnit(int id, Team team, UnitPlacement placement)
        {
            Id = id;
            Team = team;
            Definition = placement.Definition;
            Rank = placement.Rank;
            Cell = placement.Cell;
            Ability = placement.AbilityOverride ?? Definition.Ability;

            MaxHp = ScaleByRank(Definition.MaxHp);
            AttackDamage = ScaleByRank(Definition.AttackDamage);
            Hp = placement.IsWounded ? SimulationRules.WoundedStartHp(MaxHp) : MaxHp;
            IsAlive = true;

            AttackCooldown = Definition.AttackInterval / 2;
        }

        public int Id { get; }
        public Team Team { get; }
        public UnitDefinition Definition { get; }
        public int Rank { get; }
        public AbilityDefinition Ability { get; }
        public int MaxHp { get; }
        public int AttackDamage { get; }
        public StatusEffects Status { get; } = new StatusEffects();

        public Cell Cell { get; set; }

        /// <summary>Can drop to 0 or below during a tick; the unit only dies when deaths resolve.</summary>
        public int Hp { get; set; }

        public bool IsAlive { get; private set; }
        public int Mana { get; private set; }
        public int AttackCooldown { get; set; }
        public int MoveCooldown { get; set; }
        public int BasicAttackCount { get; set; }
        public BattleUnit Target { get; set; }

        /// <summary>A cell the unit lost a contest for; its next path planning treats it as blocked.</summary>
        public Cell? BlockedCell { get; set; }

        public bool IsManaFull => Ability != null && Definition.MaxMana > 0 && Mana >= Definition.MaxMana;

        /// <summary>Scales a rank 1 amount (HP, attack damage, ability damage or healing) to this unit's rank, rounding down.</summary>
        public int ScaleByRank(int rankOneAmount)
        {
            return SimulationRules.ScaleByRank(rankOneAmount, Rank);
        }

        public void GainMana(int amount)
        {
            if (Ability == null || Definition.MaxMana <= 0)
            {
                return;
            }

            Mana = Math.Min(Definition.MaxMana, Mana + amount);
        }

        public void ResetMana()
        {
            Mana = 0;
        }

        public void MarkDead()
        {
            IsAlive = false;
        }
    }
}
