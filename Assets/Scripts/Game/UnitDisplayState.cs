using System;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// The HP, mana and mana slow a unit shows, rebuilt from battle events. The simulation reports damage and healing, but mana
    /// only when gear sets it, so the other mana rules are repeated here (gain on attacking and on being hit, none while
    /// mana-blocked, half while mana-slowed, empty on a cast); a test checks that replaying a fight ends on the simulation's own final HP and mana.
    /// </summary>
    public sealed class UnitDisplayState
    {
        private readonly int maxHp;
        private readonly int maxMana;
        private int hp;
        private int shield;
        private int mana;
        private bool isManaBlocked;
        private bool isManaSlowed;

        /// <param name="maxMana">The mana needed to cast, or 0 for a unit that never gathers mana.</param>
        public UnitDisplayState(int maxHp, int maxMana)
        {
            this.maxHp = maxHp;
            this.maxMana = maxMana;
            hp = maxHp;
        }

        public int MaxHp => maxHp;
        public int MaxMana => maxMana;
        public int Hp => Math.Max(0, hp);

        /// <summary>The damage the unit's shield would still take.</summary>
        public int Shield => Math.Max(0, shield);

        public int Mana => mana;

        /// <summary>Whether the unit gains only half its mana now (a Cutpurse's Pickpocket slow): the mana bar shows it.</summary>
        public bool IsManaSlowed => isManaSlowed;

        /// <summary>Applies an event to the unit it names as <c>UnitId</c>: the attacker, victim, caster, healed, shielded, saved or regrown unit.</summary>
        public void Apply(BattleEvent battleEvent)
        {
            switch (battleEvent.Type)
            {
                case BattleEventType.Attacked:
                    GainMana(SimulationRules.MANA_PER_ATTACK);
                    break;
                case BattleEventType.Damaged:
                    hp -= battleEvent.Amount - battleEvent.Absorbed;
                    shield -= battleEvent.Absorbed;
                    if (!battleEvent.IsPulse && !battleEvent.IsShared)
                    {
                        GainMana(SimulationRules.MANA_PER_HIT);
                    }

                    break;
                case BattleEventType.SuddenDeath:
                    hp -= battleEvent.Amount;
                    break;
                case BattleEventType.Healed:
                case BattleEventType.Saved:
                    hp += battleEvent.Amount;
                    break;
                case BattleEventType.ShieldApplied:
                    shield += battleEvent.Amount;
                    break;
                case BattleEventType.Regrew:
                    hp = battleEvent.Amount;
                    shield = 0;
                    mana = 0;
                    isManaBlocked = false;
                    isManaSlowed = false;
                    break;
                case BattleEventType.ShieldEnded:
                    shield -= battleEvent.Amount;
                    break;
                case BattleEventType.Cast:
                    mana = 0;
                    break;
                case BattleEventType.ManaChanged:
                    mana = Math.Min(maxMana, battleEvent.Amount);
                    break;
                case BattleEventType.StatusApplied when battleEvent.Status == StatusKind.ManaBlock:
                    isManaBlocked = true;
                    break;
                case BattleEventType.StatusEnded when battleEvent.Status == StatusKind.ManaBlock:
                    isManaBlocked = false;
                    break;
                case BattleEventType.StatusApplied when battleEvent.Status == StatusKind.ManaSlow:
                    isManaSlowed = true;
                    break;
                case BattleEventType.StatusEnded when battleEvent.Status == StatusKind.ManaSlow:
                    isManaSlowed = false;
                    break;
            }
        }

        public float HpFraction()
        {
            return maxHp > 0 ? Math.Min(1f, Hp / (float)maxHp) : 0f;
        }

        /// <summary>The shield as a share of max HP, for the segment on the HP bar (1 at most).</summary>
        public float ShieldFraction()
        {
            return maxHp > 0 ? Math.Min(1f, Shield / (float)maxHp) : 0f;
        }

        public float ManaFraction()
        {
            return maxMana > 0 ? Math.Min(1f, mana / (float)maxMana) : 0f;
        }

        private void GainMana(int amount)
        {
            if (maxMana > 0 && !isManaBlocked)
            {
                mana = Math.Min(maxMana, mana + (isManaSlowed ? SimulationRules.SlowedMana(amount) : amount));
            }
        }
    }
}
