using System;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// The HP and mana a unit shows, rebuilt from battle events. The simulation reports damage and healing but not
    /// mana, so the mana rules are repeated here (gain on attacking and on being hit, empty on a cast); a test checks
    /// that replaying a fight ends on the simulation's own final HP and mana.
    /// </summary>
    public sealed class UnitDisplayState
    {
        private readonly int maxHp;
        private readonly int maxMana;
        private int hp;
        private int mana;

        /// <param name="maxMana">The mana needed to cast, or 0 for a unit that never gathers mana.</param>
        /// <param name="isWounded">A Wounded unit starts at half its max HP, as it does in the simulation.</param>
        public UnitDisplayState(int maxHp, int maxMana, bool isWounded = false)
        {
            this.maxHp = maxHp;
            this.maxMana = maxMana;
            hp = isWounded ? SimulationRules.WoundedStartHp(maxHp) : maxHp;
        }

        public int MaxHp => maxHp;
        public int MaxMana => maxMana;
        public int Hp => Math.Max(0, hp);
        public int Mana => mana;

        /// <summary>Applies an event to the unit it names as <c>UnitId</c>: the attacker, victim, caster or healed unit.</summary>
        public void Apply(BattleEvent battleEvent)
        {
            switch (battleEvent.Type)
            {
                case BattleEventType.Attacked:
                    GainMana(SimulationRules.MANA_PER_ATTACK);
                    break;
                case BattleEventType.Damaged:
                    hp -= battleEvent.Amount;
                    GainMana(SimulationRules.MANA_PER_HIT);
                    break;
                case BattleEventType.Healed:
                    hp += battleEvent.Amount;
                    break;
                case BattleEventType.Cast:
                    mana = 0;
                    break;
            }
        }

        public float HpFraction()
        {
            return maxHp > 0 ? Math.Min(1f, Hp / (float)maxHp) : 0f;
        }

        public float ManaFraction()
        {
            return maxMana > 0 ? Math.Min(1f, mana / (float)maxMana) : 0f;
        }

        private void GainMana(int amount)
        {
            if (maxMana > 0)
            {
                mana = Math.Min(maxMana, mana + amount);
            }
        }
    }
}
