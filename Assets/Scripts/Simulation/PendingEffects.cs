using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The damage, healing, shields, statuses and poisons queued during a tick. Nothing lands while units are still deciding;
    /// <see cref="ApplyAll"/> then lands all damage (the tick's poison pulses included), then all healing, then all shields,
    /// then all statuses and poisons. Landing damage is where the passives act: a Guard takes its share, a shield takes its
    /// part, a Death Ward may keep the unit up, Thorns hit back, a raging attacker heals, the on-hit passives act (see
    /// <see cref="HitPassives"/>) and gear with lifesteal heals the unit that dealt the damage.
    /// </summary>
    internal sealed class PendingEffects
    {
        private readonly BattleState state;
        private readonly List<DamageEntry> damages = new List<DamageEntry>();
        private readonly List<HealEntry> heals = new List<HealEntry>();
        private readonly List<ShieldEntry> shields = new List<ShieldEntry>();
        private readonly List<StatusEntry> statuses = new List<StatusEntry>();
        private readonly List<PoisonEntry> poisons = new List<PoisonEntry>();
        private readonly List<SummonEntry> summons = new List<SummonEntry>();
        private readonly List<SwapEntry> swaps = new List<SwapEntry>();

        public PendingEffects(BattleState state)
        {
            this.state = state;
        }

        /// <summary>Queues damage; crit, counter multiplier and mitigation are worked out here. A Blood Frenzy's hit halves the victim's armor first.</summary>
        public void AddDamage(BattleUnit source, BattleUnit victim, int baseDamage, DamageType type, bool isCrit, bool isBackstab = false, bool isBasicAttack = false,
            bool isExecute = false, bool halvesArmor = false)
        {
            int amount = MitigatedDamage(victim, baseDamage, type, isCrit, halvesArmor);
            damages.Add(new DamageEntry(source, victim, amount, isCrit, type, isBackstab, isBasicAttack, false, source.IsEnraged, isExecute, false));
        }

        /// <summary>Queues the poison on a victim; it starts when the tick's statuses land and replaces any poison already there.</summary>
        public void AddPoison(BattleUnit source, BattleUnit victim, int perPulse)
        {
            poisons.Add(new PoisonEntry(source, victim, perPulse));
        }

        /// <summary>Queues a summon; the unit grows when the tick's effects land, in the cell chosen then (see SummonPlacement).</summary>
        public void AddSummon(BattleUnit source, UnitDefinition unit)
        {
            summons.Add(new SummonEntry(source, unit));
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

        /// <summary>Queues a cell swap between the caster and its target; swaps land first, before the tick's damage.</summary>
        public void AddSwap(BattleUnit source, BattleUnit target)
        {
            swaps.Add(new SwapEntry(source, target));
        }

        public void ApplyAll()
        {
            ApplySwaps();
            QueuePoisonPulses();
            ApplyDamage();
            ApplyHeals();
            ApplyShields();
            ApplyStatuses();
            ApplyPoisons();
            ApplySummons();
        }

        /// <summary>Crit and the victim's armor or magic resist (halved while it is hexed) turn a base damage into what lands.</summary>
        private int MitigatedDamage(BattleUnit victim, int baseDamage, DamageType type, bool isCrit, bool halvesArmor = false)
        {
            int armor = victim.ArmorAt(state.Tick);
            if (halvesArmor)
            {
                armor /= SimulationRules.BLOOD_FRENZY_ARMOR_DIVISOR;
            }

            return DamageCalculator.Calculate(baseDamage, type, isCrit, armor, victim.MagicResistAt(state.Tick));
        }

        /// <summary>
        /// Every poisoned unit whose pulse is due takes magic damage, cut by its magic resist. A pulse is not a hit: it
        /// queues after the tick's hits and skips Guard, Thorns and mana (see <see cref="Land"/> and <see cref="Hurt"/>).
        /// </summary>
        private void QueuePoisonPulses()
        {
            foreach (BattleUnit victim in state.Units)
            {
                if (!victim.IsAlive || victim.Hp <= 0 || !victim.IsPoisonPulseDue(state.Tick))
                {
                    continue;
                }

                BattleUnit source = victim.PoisonSource;
                int amount = MitigatedDamage(victim, victim.PoisonPerPulse, DamageType.Magic, false);
                damages.Add(new DamageEntry(source, victim, amount, false, DamageType.Magic, false, false, false, false, false, true));
            }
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
            bool isHit = !entry.IsThorns && !entry.IsPoison;
            int amount = isHit ? HitPassives.Shatter(state, victim, entry.Amount) : entry.Amount;

            BattleUnit guard = isHit ? PassiveRules.FindGuard(state, victim) : null;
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
                ReturnGuardedDamage(entry, guard, guardShare);
            }

            if (isHit)
            {
                ReturnThorns(entry);
                HitPassives.AfterHit(state, this, entry.Source, victim);
            }

            if (entry.IsBasicAttack)
            {
                HealRagingAttacker(entry);
            }

            HealLifestealSource(entry);
        }

        /// <summary>Hurts one unit: its shield takes what it can, then HP; a ready Death Ward (or Undying Rage) turns a fatal blow into 1 HP and a heal.</summary>
        private void Hurt(DamageEntry entry, BattleUnit target, int amount)
        {
            int absorbed = target.AbsorbWithShield(amount);
            int lostHp = amount - absorbed;

            BattleUnit ward = lostHp > 0 && target.Hp > 0 && target.Hp - lostHp <= 0 ? DeathWards.TrySpend(state, target) : null;
            if (ward != null)
            {
                lostHp = target.Hp - 1;
            }

            bool wasUp = target.Hp > 0;
            target.Hp -= lostHp;
            if (!entry.IsPoison)
            {
                target.GainMana(SimulationRules.MANA_PER_HIT);
            }

            state.Emit(BattleEvent.Damaged(state.Tick, target.Id, entry.Source.Id, absorbed + lostHp, entry.IsCrit, entry.Type, entry.IsBackstab, absorbed,
                entry.IsThorns, entry.IsExecute, entry.IsPoison));

            if (ward != null)
            {
                int healed = Math.Min(HealingReceived(target, ward.PassiveAmount), target.MaxHp - target.Hp);
                target.Hp += healed;
                state.Emit(BattleEvent.Saved(state.Tick, target.Id, ward.Id, healed));
                DeathWards.ApplyRiders(state, this, ward, target);
            }

            if (wasUp && target.Hp <= 0)
            {
                target.KilledBy ??= entry.Source;
                StealOnKill(entry, target);
            }

            if (absorbed > 0 && target.Shield == 0)
            {
                StunShieldBreaker(entry, target);
            }
        }

        /// <summary>A shield whose giver's move has the shield-break stun rider broke: the enemy that broke it is stunned, landing with the tick's statuses.</summary>
        private void StunShieldBreaker(DamageEntry entry, BattleUnit target)
        {
            BattleUnit giver = target.ShieldGiver;
            AbilityDefinition giverAbility = giver?.Ability;
            if (giverAbility != null && giverAbility.Rider == AbilityRider.ShieldBreakStun && entry.Source.Team != target.Team)
            {
                AddStatus(giver, entry.Source, StatusKind.Stun, giverAbility.RiderAmount);
            }
        }

        /// <summary>
        /// A Cutpurse that lands the killing blow of a basic attack or a cast steals gold, and so does each Gang Up next to the
        /// ally that landed it. Thorns and poison are not blows anyone lands.
        /// </summary>
        private void StealOnKill(DamageEntry entry, BattleUnit victim)
        {
            if (entry.IsThorns || entry.IsPoison)
            {
                return;
            }

            if (PassiveFamily.Pickpockets(entry.Source.Definition.Passive))
            {
                state.Emit(BattleEvent.Pickpocketed(state.Tick, entry.Source.Id, victim.Id, SimulationRules.PICKPOCKET_GOLD));
            }

            foreach (BattleUnit thief in state.Units)
            {
                if (HitPassives.GangsUpWith(thief, entry.Source))
                {
                    state.Emit(BattleEvent.Pickpocketed(state.Tick, thief.Id, victim.Id, SimulationRules.PICKPOCKET_GOLD));
                }
            }
        }

        /// <summary>
        /// A Warden sends the share it guarded back to the attacker as magic damage, cut by the attacker's magic resist. Like
        /// thorns, it lands in the same pass and is never guarded nor sent back again.
        /// </summary>
        private void ReturnGuardedDamage(DamageEntry entry, BattleUnit guard, int guardShare)
        {
            if (!guard.IsAlive || !PassiveRules.ReturnsGuardedDamage(guard))
            {
                return;
            }

            int amount = MitigatedDamage(entry.Source, guardShare, DamageType.Magic, false);
            damages.Add(new DamageEntry(guard, entry.Source, amount, false, DamageType.Magic, false, false, true, false, false, false));
        }

        /// <summary>A caster and its target trade cells, when both are still standing. Each move is announced like a step.</summary>
        private void ApplySwaps()
        {
            foreach (SwapEntry entry in swaps)
            {
                BattleUnit caster = entry.Source;
                BattleUnit target = entry.Target;
                if (!caster.IsAlive || caster.Hp <= 0 || !target.IsAlive || target.Hp <= 0)
                {
                    continue;
                }

                Cell casterCell = caster.Cell;
                Cell targetCell = target.Cell;
                state.Grid.Swap(caster, target);
                state.Emit(BattleEvent.Moved(state.Tick, caster.Id, casterCell, targetCell));
                state.Emit(BattleEvent.Moved(state.Tick, target.Id, targetCell, casterCell));
            }

            swaps.Clear();
        }

        /// <summary>
        /// A melee attacker whose basic attack hit a unit with Thorns (its own, or a Thicket's next to it) takes the thorns damage: a
        /// fixed amount, which nothing mitigates. A Bramble Hide's Thorns hit every attacker, ranged attacks and moves included.
        /// </summary>
        private void ReturnThorns(DamageEntry entry)
        {
            BattleUnit thorns = HitPassives.FindThorns(state, entry.Victim);
            if (thorns == null || thorns.PassiveAmount <= 0)
            {
                return;
            }

            bool isMeleeAttack = entry.IsBasicAttack && entry.Source.Definition.AttackRange == 1;
            if (isMeleeAttack || PassiveFamily.ThornsHitEveryAttacker(thorns.Definition.Passive))
            {
                damages.Add(new DamageEntry(thorns, entry.Source, thorns.PassiveAmount, false, DamageType.Physical, false, false, true, false, false, false));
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

        /// <summary>
        /// A living unit with lifesteal heals for its share of any damage it dealt: attacks, moves, Thorns, a Warden's
        /// returned damage and poison pulses. The heal lands with the tick's other healing.
        /// </summary>
        private void HealLifestealSource(DamageEntry entry)
        {
            BattleUnit source = entry.Source;
            int healed = entry.Amount * source.LifestealPercent / 100;
            if (source.IsAlive && healed > 0)
            {
                AddHeal(source, source, healed);
            }
        }

        private void ApplyHeals()
        {
            foreach (HealEntry entry in heals)
            {
                int received = HealingReceived(entry.Target, entry.Amount);
                int restored = Math.Min(received, entry.Target.MaxHp - entry.Target.Hp);
                if (restored > 0)
                {
                    entry.Target.Hp += restored;
                    state.Emit(BattleEvent.Healed(state.Tick, entry.Target.Id, entry.Source.Id, restored));
                }

                ShieldOverflow(entry, received - Math.Max(restored, 0));
            }

            heals.Clear();
        }

        /// <summary>Healing past full HP from a move with the overflow rider becomes a shield from the healer.</summary>
        private void ShieldOverflow(HealEntry entry, int overflow)
        {
            AbilityDefinition ability = entry.Source.Ability;
            if (overflow > 0 && entry.Target.Hp > 0 && ability != null && ability.Rider == AbilityRider.OverflowShield)
            {
                entry.Target.AddShield(overflow, state.Tick, entry.Source);
                state.Emit(BattleEvent.ShieldApplied(state.Tick, entry.Target.Id, entry.Source.Id, overflow));
            }
        }

        /// <summary>Healing a unit receives: halved while it is poisoned or under a healing cut. Shields are not healing and are never halved.</summary>
        private int HealingReceived(BattleUnit target, int amount)
        {
            return target.IsHealingCut(state.Tick) ? amount / SimulationRules.POISON_HEALING_DIVISOR : amount;
        }

        private void ApplyShields()
        {
            foreach (ShieldEntry entry in shields)
            {
                if (entry.Target.Hp <= 0)
                {
                    continue;
                }

                entry.Target.AddShield(entry.Amount, state.Tick, entry.Source);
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

        private void ApplyPoisons()
        {
            foreach (PoisonEntry entry in poisons)
            {
                if (entry.Target.Hp <= 0)
                {
                    continue;
                }

                entry.Target.Poison(entry.Source, entry.PerPulse, state.Tick);
                state.Emit(BattleEvent.PoisonApplied(state.Tick, entry.Target.Id, entry.Source.Id, SimulationRules.POISON_TICKS));
            }

            poisons.Clear();
        }

        /// <summary>Grows each queued unit in the order the summoners cast. A summoner whose side has no empty cell grows nothing.</summary>
        private void ApplySummons()
        {
            foreach (SummonEntry entry in summons)
            {
                if (SummonPlacement.TryFindCell(state.Grid, entry.Source, out Cell cell))
                {
                    state.AddSummoned(entry.Source, entry.Unit, cell);
                }
            }

            summons.Clear();
        }

        private readonly struct DamageEntry
        {
            public DamageEntry(BattleUnit source, BattleUnit victim, int amount, bool isCrit, DamageType type, bool isBackstab, bool isBasicAttack, bool isThorns, bool sourceWasRaging,
                bool isExecute, bool isPoison)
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
                IsExecute = isExecute;
                IsPoison = isPoison;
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
            public bool IsExecute { get; }
            public bool IsPoison { get; }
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

        private readonly struct PoisonEntry
        {
            public PoisonEntry(BattleUnit source, BattleUnit target, int perPulse)
            {
                Source = source;
                Target = target;
                PerPulse = perPulse;
            }

            public BattleUnit Source { get; }
            public BattleUnit Target { get; }
            public int PerPulse { get; }
        }

        private readonly struct SummonEntry
        {
            public SummonEntry(BattleUnit source, UnitDefinition unit)
            {
                Source = source;
                Unit = unit;
            }

            public BattleUnit Source { get; }
            public UnitDefinition Unit { get; }
        }

        private readonly struct SwapEntry
        {
            public SwapEntry(BattleUnit source, BattleUnit target)
            {
                Source = source;
                Target = target;
            }

            public BattleUnit Source { get; }
            public BattleUnit Target { get; }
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
