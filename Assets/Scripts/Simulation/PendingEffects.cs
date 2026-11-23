using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The damage, healing and statuses queued during a tick. Nothing lands while units are still deciding;
    /// <see cref="ApplyAll"/> then lands all damage, then all healing, then all statuses.
    /// </summary>
    internal sealed class PendingEffects
    {
        private readonly BattleState state;
        private readonly List<DamageEntry> damages = new List<DamageEntry>();
        private readonly List<HealEntry> heals = new List<HealEntry>();
        private readonly List<StatusEntry> statuses = new List<StatusEntry>();

        public PendingEffects(BattleState state)
        {
            this.state = state;
        }

        /// <summary>Queues damage; crit, counter multiplier and mitigation are worked out here.</summary>
        public void AddDamage(BattleUnit source, BattleUnit victim, int baseDamage, DamageType type, bool isCrit, bool isBackstab = false)
        {
            int counterPermille = state.Counters.GetPermille(source.Definition.ClassId, victim.Definition.ClassId);
            int amount = DamageCalculator.Calculate(baseDamage, type, isCrit, counterPermille, victim.Definition.Armor, victim.Definition.MagicResist);
            damages.Add(new DamageEntry(source, victim, amount, isCrit, type, isBackstab));
        }

        public void AddHeal(BattleUnit source, BattleUnit target, int amount)
        {
            heals.Add(new HealEntry(source, target, amount));
        }

        public void AddStatus(BattleUnit source, BattleUnit target, StatusKind kind, int ticks)
        {
            statuses.Add(new StatusEntry(source, target, kind, ticks));
        }

        public void ApplyAll()
        {
            ApplyDamage();
            ApplyHeals();
            ApplyStatuses();
        }

        private void ApplyDamage()
        {
            foreach (DamageEntry entry in damages)
            {
                entry.Victim.Hp -= entry.Amount;
                entry.Victim.GainMana(SimulationRules.MANA_PER_HIT);
                state.Emit(BattleEvent.Damaged(state.Tick, entry.Victim.Id, entry.Source.Id, entry.Amount, entry.IsCrit, entry.Type, entry.IsBackstab));
            }

            damages.Clear();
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
            public DamageEntry(BattleUnit source, BattleUnit victim, int amount, bool isCrit, DamageType type, bool isBackstab)
            {
                Source = source;
                Victim = victim;
                Amount = amount;
                IsCrit = isCrit;
                Type = type;
                IsBackstab = isBackstab;
            }

            public BattleUnit Source { get; }
            public BattleUnit Victim { get; }
            public int Amount { get; }
            public bool IsCrit { get; }
            public DamageType Type { get; }
            public bool IsBackstab { get; }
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
