using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The damage, healing, shields and statuses queued during a tick. Nothing lands while units are still deciding;
    /// <see cref="ApplyAll"/> then lands all damage, then all healing, then all shields, then all statuses.
    /// Landing damage is where the passives act: a Guard takes its share, a shield takes its part, a Death Ward may
    /// keep the unit up, Thorns hit back and a raging attacker heals.
    /// </summary>
    internal sealed class PendingEffects
    {
        private readonly BattleState state;
        private readonly List<DamageEntry> damages = new List<DamageEntry>();
        private readonly List<HealEntry> heals = new List<HealEntry>();
        private readonly List<ShieldEntry> shields = new List<ShieldEntry>();
        private readonly List<StatusEntry> statuses = new List<StatusEntry>();

        public PendingEffects(BattleState state)
        {
            this.state = state;
        }

        /// <summary>Queues damage; crit, counter multiplier and mitigation are worked out here.</summary>
        public void AddDamage(BattleUnit source, BattleUnit victim, int baseDamage, DamageType type, bool isCrit, bool isBackstab = false, bool isBasicAttack = false)
        {
            int counterPermille = state.Counters.GetPermille(source.Definition.ClassId, victim.Definition.ClassId);
            int amount = DamageCalculator.Calculate(baseDamage, type, isCrit, counterPermille, victim.Definition.Armor, victim.Definition.MagicResist);
            damages.Add(new DamageEntry(source, victim, amount, isCrit, type, isBackstab, isBasicAttack, false, source.IsEnraged));
        }

        public void AddHeal(BattleUnit source, BattleUnit target, int amount)
        {
            heals.Add(new HealEntry(source, target, amount));
        }

        public void AddShield(BattleUnit source, BattleUnit target, int amount)
        {
            shields.Add(new ShieldEntry(source, target, amount));
        }

        public void AddStatus(BattleUnit source, BattleUnit target, StatusKind kind, int ticks)
        {
            statuses.Add(new StatusEntry(source, target, kind, ticks));
        }

        public void ApplyAll()
        {
            ApplyDamage();
            ApplyHeals();
            ApplyShields();
            ApplyStatuses();
        }

        private void ApplyDamage()
        {
            // Thorns damage is queued while the list is being landed, so it lands in the same pass, after the hits of this tick.
            for (int i = 0; i < damages.Count; i++)
            {
                Land(damages[i]);
            }

            damages.Clear();
        }

        private void Land(DamageEntry entry)
        {
            BattleUnit victim = entry.Victim;
            int amount = entry.Amount;

            BattleUnit guard = entry.IsThorns ? null : PassiveRules.FindGuard(state, victim);
            int guardShare = guard != null ? amount / SimulationRules.GUARD_SHARE_DIVISOR : 0;
            if (guardShare > 0)
            {
                Hurt(entry, guard, guardShare);
                amount -= guardShare;
            }

            Hurt(entry, victim, amount);

            if (guardShare > 0)
            {
                state.Emit(BattleEvent.Guarded(state.Tick, guard.Id, victim.Id, guardShare));
            }

            if (entry.IsBasicAttack)
            {
                ReturnThorns(entry);
                HealRagingAttacker(entry);
            }
        }

        /// <summary>Hurts one unit: its shield takes what it can, then HP; a ready Death Ward turns a fatal blow into 1 HP and a heal.</summary>
        private void Hurt(DamageEntry entry, BattleUnit target, int amount)
        {
            int absorbed = target.AbsorbWithShield(amount);
            int lostHp = amount - absorbed;

            BattleUnit ward = lostHp > 0 && target.Hp > 0 && target.Hp - lostHp <= 0 ? PassiveRules.FindReadyDeathWard(state, target) : null;
            if (ward != null)
            {
                ward.WardUsed = true;
                lostHp = target.Hp - 1;
            }

            target.Hp -= lostHp;
            target.GainMana(SimulationRules.MANA_PER_HIT);
            state.Emit(BattleEvent.Damaged(state.Tick, target.Id, entry.Source.Id, absorbed + lostHp, entry.IsCrit, entry.Type, entry.IsBackstab, absorbed, entry.IsThorns));

            if (ward != null)
            {
                int healed = Math.Min(ward.PassiveAmount, target.MaxHp - target.Hp);
                target.Hp += healed;
                state.Emit(BattleEvent.Saved(state.Tick, target.Id, ward.Id, healed));
            }
        }

        /// <summary>A melee attacker whose basic attack hit a Thorns unit takes the thorns damage: a fixed amount, which nothing mitigates.</summary>
        private void ReturnThorns(DamageEntry entry)
        {
            BattleUnit thorns = entry.Victim;
            bool isMelee = entry.Source.Definition.AttackRange == 1;
            if (isMelee && thorns.IsAlive && thorns.Definition.Passive == UnitPassive.Thorns && thorns.PassiveAmount > 0)
            {
                damages.Add(new DamageEntry(thorns, entry.Source, thorns.PassiveAmount, false, DamageType.Physical, false, false, true, false));
            }
        }

        /// <summary>
        /// A raging attacker heals for a share of the damage its basic attack dealt. Whether it was raging is decided when the
        /// attack is queued, from the start of the tick, so the order damage lands in never matters. The heal lands with the
        /// tick's other healing.
        /// </summary>
        private void HealRagingAttacker(DamageEntry entry)
        {
            int healed = entry.Amount * SimulationRules.RAGE_HEAL_PERCENT / 100;
            if (entry.SourceWasRaging && healed > 0)
            {
                AddHeal(entry.Source, entry.Source, healed);
            }
        }

        private void ApplyHeals()
        {
            foreach (HealEntry entry in heals)
            {
                int restored = Math.Min(entry.Amount, entry.Target.MaxHp - entry.Target.Hp);
                if (restored <= 0)
                {
                    continue;
                }

                entry.Target.Hp += restored;
                state.Emit(BattleEvent.Healed(state.Tick, entry.Target.Id, entry.Source.Id, restored));
            }

            heals.Clear();
        }

        private void ApplyShields()
        {
            foreach (ShieldEntry entry in shields)
            {
                if (entry.Target.Hp <= 0)
                {
                    continue;
                }

                entry.Target.AddShield(entry.Amount, state.Tick);
                state.Emit(BattleEvent.ShieldApplied(state.Tick, entry.Target.Id, entry.Source.Id, entry.Amount));
            }

            shields.Clear();
        }

        private void ApplyStatuses()
        {
            foreach (StatusEntry entry in statuses)
            {
                if (entry.Target.Hp <= 0)
                {
                    continue;
                }

                entry.Target.Status.Apply(entry.Kind, state.Tick, entry.Ticks);
                state.Emit(BattleEvent.StatusApplied(state.Tick, entry.Target.Id, entry.Source.Id, entry.Kind, entry.Ticks));
            }

            statuses.Clear();
        }

        private readonly struct DamageEntry
        {
            public DamageEntry(BattleUnit source, BattleUnit victim, int amount, bool isCrit, DamageType type, bool isBackstab, bool isBasicAttack, bool isThorns, bool sourceWasRaging)
            {
                Source = source;
                Victim = victim;
                Amount = amount;
                IsCrit = isCrit;
                Type = type;
                IsBackstab = isBackstab;
                IsBasicAttack = isBasicAttack;
                IsThorns = isThorns;
                SourceWasRaging = sourceWasRaging;
            }

            public BattleUnit Source { get; }
            public BattleUnit Victim { get; }
            public int Amount { get; }
            public bool IsCrit { get; }
            public DamageType Type { get; }
            public bool IsBackstab { get; }
            public bool IsBasicAttack { get; }
            public bool IsThorns { get; }
            public bool SourceWasRaging { get; }
        }

        private readonly struct HealEntry
        {
            public HealEntry(BattleUnit source, BattleUnit target, int amount)
            {
                Source = source;
                Target = target;
                Amount = amount;
            }

            public BattleUnit Source { get; }
            public BattleUnit Target { get; }
            public int Amount { get; }
        }

        private readonly struct ShieldEntry
        {
            public ShieldEntry(BattleUnit source, BattleUnit target, int amount)
            {
                Source = source;
                Target = target;
                Amount = amount;
            }

            public BattleUnit Source { get; }
            public BattleUnit Target { get; }
            public int Amount { get; }
        }

        private readonly struct StatusEntry
        {
            public StatusEntry(BattleUnit source, BattleUnit target, StatusKind kind, int ticks)
            {
                Source = source;
                Target = target;
                Kind = kind;
                Ticks = ticks;
            }

            public BattleUnit Source { get; }
            public BattleUnit Target { get; }
            public StatusKind Kind { get; }
            public int Ticks { get; }
        }
    }
}
