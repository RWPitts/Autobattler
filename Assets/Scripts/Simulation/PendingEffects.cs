using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The damage, healing, shields, statuses, poisons and burns queued during a tick. Nothing lands while units are still deciding;
    /// <see cref="ApplyAll"/> first moves units (swaps, then pushes), then lands all damage (the tick's poison and burn pulses
    /// included), then all healing, then all shields, then all statuses, poisons and burns, then mana drains (a delayed status waits for its tick). Landing damage is where the passives act: a Guard takes its share, a shield takes its
    /// part, a Death Ward may keep the unit up (or a Last Stand take the blow), Thorns hit back, a raging attacker heals, the on-hit passives act (see
    /// <see cref="HitPassives"/>) and gear with lifesteal heals the unit that dealt the damage. An Assassin's Edge hit skips the Guard,
    /// the shield and every save (see <see cref="AssassinsEdge"/>), a broken shield sets off a Challenge (see <see cref="Challenge"/>), and a Cursed unit's
    /// damage is shared with the other Cursed units of its side by a Curse Link (see <see cref="CurseLink"/>). The origin traits act there too: a
    /// Feyborn unit may ignore the hit and a hit chills (Frostborn) or burns (Emberborn). The class
    /// traits change a hit's base damage when it is queued (see <see cref="ClassDamage"/>), a Rogue's killing blow stealths it, and
    /// a Cleric's move overflow shields (see <see cref="ClericGrace"/>). A move's heal and the shield a unit holds carry their
    /// giver's rider (see <see cref="HealRiders"/> and <see cref="ShieldRiders"/>), and an immune unit ignores the statuses and
    /// pushes it is immune to (see <see cref="Immunities"/>).
    /// </summary>
    internal sealed class PendingEffects
    {
        private readonly BattleState state;
        private readonly List<DamageEntry> damages = new List<DamageEntry>();
        private readonly List<HealEntry> heals = new List<HealEntry>();
        private readonly List<ShieldEntry> shields = new List<ShieldEntry>();
        private readonly List<StatusEntry> statuses = new List<StatusEntry>();
        private readonly List<DamageOverTimeEntry> poisons = new List<DamageOverTimeEntry>();
        private readonly List<DamageOverTimeEntry> burns = new List<DamageOverTimeEntry>();
        private readonly List<SummonEntry> summons = new List<SummonEntry>();
        private readonly List<SwapEntry> swaps = new List<SwapEntry>();
        private readonly List<PushEntry> pushes = new List<PushEntry>();
        private readonly List<StatusEntry> delayedStatuses = new List<StatusEntry>();
        private readonly List<SwapEntry> manaDrains = new List<SwapEntry>();
        private readonly List<SwapEntry> cleanses = new List<SwapEntry>();
        private readonly List<CellFireEntry> cellFires = new List<CellFireEntry>();

        public PendingEffects(BattleState state)
        {
            this.state = state;
        }

        /// <summary>
        /// Queues a hit; the class rules' changes, crit and mitigation are worked out here. A Blood Frenzy's hit halves the victim's
        /// armor first. A move with lifesteal heals its caster <paramref name="lifestealPercent"/> of what lands.
        /// </summary>
        public void AddDamage(BattleUnit source, BattleUnit victim, int baseDamage, DamageType type, bool isCrit, bool isBackstab = false, bool isBasicAttack = false,
            bool isExecute = false, bool halvesArmor = false, int lifestealPercent = 0)
        {
            int amount = MitigatedDamage(victim, ClassDamage.Adjust(state, source, victim, baseDamage), type, isCrit, halvesArmor);
            damages.Add(new DamageEntry(source, victim, amount, isCrit, type, isBackstab, isBasicAttack, false, source.IsEnraged, isExecute, false,
                lifestealPercent: lifestealPercent));
        }

        /// <summary>
        /// Queues a Mirrorblade's splash: <paramref name="baseDamage"/> cut by the victim's armor or magic resist, never a crit. It
        /// is not a hit: no class rule changes it, and it gives no mana and sets off no Guard, Thorns or on-hit passive.
        /// </summary>
        public void AddSplash(BattleUnit source, BattleUnit victim, int baseDamage, DamageType type)
        {
            int amount = MitigatedDamage(victim, baseDamage, type, false);
            damages.Add(new DamageEntry(source, victim, amount, false, type, false, false, false, false, false, false, isSplash: true));
        }

        /// <summary>
        /// Queues an Execute's finishing blow: when it lands, after the tick's earlier hits, the victim takes its HP and shield, so
        /// it falls unless a save (a Death Ward, Undying Rage or Hold On) keeps it up.
        /// </summary>
        public void AddExecute(BattleUnit source, BattleUnit victim)
        {
            damages.Add(new DamageEntry(source, victim, 0, false, DamageType.Physical, false, true, false, false, true, false, isFinishing: true));
        }

        /// <summary>Queues the poison on a victim; it starts when the tick's statuses land and replaces any poison already there.</summary>
        public void AddPoison(BattleUnit source, BattleUnit victim, int perPulse)
        {
            poisons.Add(new DamageOverTimeEntry(source, victim, perPulse));
        }

        /// <summary>
        /// Queues a burn on a victim; it starts with the tick's poisons. A burn already there takes the new source and damage and is
        /// extended but keeps its pulse rhythm (a poison stays).
        /// </summary>
        public void AddBurn(BattleUnit source, BattleUnit victim, int perPulse)
        {
            burns.Add(new DamageOverTimeEntry(source, victim, perPulse));
        }

        /// <summary>Queues a summon; the unit grows when the tick's effects land, in the cell chosen then (see SummonPlacement).</summary>
        public void AddSummon(BattleUnit source, UnitDefinition unit)
        {
            summons.Add(new SummonEntry(source, unit));
        }

        /// <summary>Queues healing; <paramref name="isMove"/> marks a move's heal (not an aura, lifesteal or gear), for a Cleric's overflow.</summary>
        public void AddHeal(BattleUnit source, BattleUnit target, int amount, bool isMove = false)
        {
            heals.Add(new HealEntry(source, target, amount, isMove));
        }

        /// <summary>Heals at once, with the usual healing cuts and a Healed event for the HP restored; returns the healing past full HP, which is lost.</summary>
        public int HealNow(BattleUnit source, BattleUnit target, int amount)
        {
            int received = HealingReceived(target, amount);
            int restored = Math.Max(0, Math.Min(received, target.MaxHp - target.Hp));
            if (restored > 0)
            {
                target.Hp += restored;
                state.Emit(BattleEvent.Healed(state.Tick, target.Id, source.Id, restored));
            }

            return received - restored;
        }

        public void AddShield(BattleUnit source, BattleUnit target, int amount)
        {
            shields.Add(new ShieldEntry(source, target, amount));
        }

        /// <summary>Queues a status; with <paramref name="delayTicks"/> it lands with the statuses of that many ticks later instead.</summary>
        public void AddStatus(BattleUnit source, BattleUnit target, StatusKind kind, int ticks, int delayTicks = 0, int percent = 0)
        {
            var entry = new StatusEntry(source, target, kind, ticks, state.Tick + delayTicks, percent);
            (delayTicks > 0 ? delayedStatuses : statuses).Add(entry);
        }

        /// <summary>Queues Mend's cleanse of one effect from the target; it lands just before the tick's healing.</summary>
        public void AddCleanse(BattleUnit source, BattleUnit target)
        {
            cleanses.Add(new SwapEntry(source, target));
        }

        /// <summary>
        /// Queues a fire on the cell <paramref name="cellOf"/> stands on once the tick's swaps and pushes (and its damage) have landed, even if
        /// that unit then falls. The fire is the caster's side's as it casts.
        /// </summary>
        public void AddCellFire(BattleUnit caster, BattleUnit cellOf, int perPulse)
        {
            cellFires.Add(new CellFireEntry(caster, caster.Team, cellOf, perPulse));
        }

        /// <summary>Queues emptying the target's mana; it lands after the tick's damage, so the mana the hit gave goes too.</summary>
        public void AddManaDrain(BattleUnit source, BattleUnit target)
        {
            manaDrains.Add(new SwapEntry(source, target));
        }

        /// <summary>Queues a cell swap between the caster and its target; swaps land first, before the tick's damage.</summary>
        public void AddSwap(BattleUnit source, BattleUnit target)
        {
            swaps.Add(new SwapEntry(source, target));
        }

        /// <summary>
        /// Queues a push of the target <paramref name="rows"/> rows away from the source's side (a negative number pulls it toward
        /// it); pushes land right after swaps, in the order queued.
        /// </summary>
        public void AddPush(BattleUnit source, BattleUnit target, int rows = 1)
        {
            pushes.Add(new PushEntry(target, rows));
        }

        public void ApplyAll()
        {
            ApplySwaps();
            ApplyPushes();
            QueuePulses();
            ApplyDamage();
            ApplyCleanses();
            ApplyHeals();
            ApplyShields();
            ApplyStatuses();
            ApplyPoisons();
            ApplyBurns();
            ApplyManaDrains();
            ApplyCellFires();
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
        /// Every poisoned or burning unit whose pulse is due takes magic damage, cut by its magic resist (its poison first, then
        /// its burn). A pulse is not a hit: it queues after the tick's hits and skips Guard, Thorns and mana (see <see cref="Land"/>
        /// and <see cref="Hurt"/>).
        /// </summary>
        private void QueuePulses()
        {
            foreach (BattleUnit victim in state.Units)
            {
                if (!victim.IsAlive || victim.Hp <= 0)
                {
                    continue;
                }

                QueuePulse(victim, victim.Poison, false);
                QueuePulse(victim, victim.Burn, true);
            }
        }

        private void QueuePulse(BattleUnit victim, DamageOverTime damageOverTime, bool isBurn)
        {
            if (!damageOverTime.IsPulseDue(state.Tick))
            {
                return;
            }

            int amount = MitigatedDamage(victim, damageOverTime.PerPulse, DamageType.Magic, false);
            damages.Add(new DamageEntry(damageOverTime.Source, victim, amount, false, DamageType.Magic, false, false, false, false, false, !isBurn, isBurn));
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
            if (entry.IsFinishing)
            {
                if (victim.IsAlive && victim.Hp > 0)
                {
                    Hurt(entry, victim, victim.Hp + victim.Shield);
                }

                return;
            }

            bool isHit = entry.IsHit;
            if (isHit && FeybornGlamour.TryIgnore(state, this, entry.Source, victim, entry.Amount))
            {
                return;
            }

            int amount = isHit ? HitPassives.Shatter(state, victim, entry.Amount) : entry.Amount;
            AbilityRider shieldRider = isHit ? ShieldRiders.Held(victim) : AbilityRider.None;
            if (isHit)
            {
                AssassinsEdge.TellSkip(state, entry.Source, victim, amount);
            }

            BattleUnit guard = isHit && !AssassinsEdge.Has(entry.Source) ? PassiveRules.FindGuard(state, victim) : null;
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
                ReturnThorns(entry, shieldRider);
                HitPassives.AfterHit(state, this, entry.Source, victim);
                ShieldRiders.AfterHit(this, entry.Source, victim, shieldRider);
                if (amount > 0)
                {
                    FrostbornChill.OnHit(state, this, entry.Source, victim);
                }

                EmberbornFlames.OnHit(state, this, entry.Source, victim);
            }

            if (entry.IsBasicAttack)
            {
                HealRagingAttacker(entry);
            }

            HealLifestealSource(entry);
        }

        /// <summary>
        /// Hurts one unit: its shield takes what it can, then HP; Hold On turns a fatal blow into 1 HP, else a ready Death Ward (or
        /// Undying Rage) turns it into 1 HP and a heal. An Assassin's Edge hit skips the shield and every save.
        /// </summary>
        private void Hurt(DamageEntry entry, BattleUnit target, int amount)
        {
            bool isEdge = entry.IsHit && AssassinsEdge.Has(entry.Source);
            int absorbed = isEdge ? 0 : target.AbsorbWithShield(amount);
            int lostHp = amount - absorbed;

            bool wouldFall = lostHp > 0 && target.Hp > 0 && target.Hp - lostHp <= 0;
            bool canBeSaved = wouldFall && !isEdge;
            bool holdsOn = canBeSaved && target.Status.IsActive(StatusKind.HoldOn, state.Tick);
            BattleUnit ward = canBeSaved && !holdsOn ? DeathWards.TrySpend(state, target) : null;
            BattleUnit lastStand = canBeSaved && !holdsOn && ward == null ? LastStand.TrySpend(state, target) : null;
            if (holdsOn || ward != null)
            {
                lostHp = target.Hp - 1;
            }

            int takenByLastStand = lastStand != null ? lostHp : 0;
            lostHp -= takenByLastStand;

            bool wasUp = target.Hp > 0;
            target.Hp -= lostHp;
            if (!entry.IsPulse && !entry.IsSplash && !entry.IsShared)
            {
                target.GainMana(SimulationRules.MANA_PER_HIT, state.Tick);
            }

            state.Emit(BattleEvent.Damaged(state.Tick, target.Id, entry.Source.Id, absorbed + lostHp, entry.IsCrit, entry.Type, entry.IsBackstab, absorbed,
                entry.IsThorns, entry.IsExecute, entry.IsPoison, entry.IsBurn, entry.IsShared));
            if (wasUp && !entry.IsShared)
            {
                ShareThroughCurseLink(entry, target, absorbed + lostHp);
            }

            if (lastStand != null)
            {
                LastStand.TakeBlow(state, lastStand, target, entry.Source, takenByLastStand, entry.IsCrit, entry.Type);
            }

            if (ward != null)
            {
                int healed = Math.Min(HealingReceived(target, ward.PassiveAmount), target.MaxHp - target.Hp);
                target.Hp += healed;
                state.Emit(BattleEvent.Saved(state.Tick, target.Id, ward.Id, healed));
                DeathWards.ApplyRiders(state, this, ward, target, entry.Source);
            }

            if (wasUp && target.Hp <= 0)
            {
                target.KilledBy ??= entry.Source;
                StealOnKill(entry, target);
                if (entry.IsHit)
                {
                    RogueAmbush.OnKillingBlow(state, this, entry.Source, target);
                    ShadowStep.OnKillingBlow(entry.Source, target);
                }
            }

            if (absorbed > 0 && target.Shield == 0)
            {
                StunShieldBreaker(entry, target);
                Challenge.OnShieldBroken(state, target);
            }
        }

        /// <summary>
        /// A Cursed unit took damage: a Curse Link Warlock of the other side sends its share to every other Cursed unit of the victim's
        /// side, once however many such Warlocks there are. Each share is cut by its receiver's armor or magic resist and lands in the
        /// same pass; it is not a hit and is never shared again.
        /// </summary>
        private void ShareThroughCurseLink(DamageEntry entry, BattleUnit victim, int taken)
        {
            int share = taken * SimulationRules.CURSE_LINK_SHARE_PERCENT / 100;
            BattleUnit warlock = share > 0 ? CurseLink.SharerFor(state, victim) : null;
            if (warlock == null)
            {
                return;
            }

            bool isTold = false;
            foreach (BattleUnit other in state.Units)
            {
                if (CurseLink.SharesWith(state, victim, other))
                {
                    if (!isTold)
                    {
                        state.Emit(BattleEvent.CapstoneFired(state.Tick, warlock.Id, victim.Id, ClassCapstone.CurseLink));
                        isTold = true;
                    }

                    int amount = MitigatedDamage(other, share, entry.Type, false);
                    damages.Add(new DamageEntry(warlock, other, amount, false, entry.Type, false, false, false, false, false, false, isShared: true));
                }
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
        /// ally that landed it. Thorns, poison, burns and splashes are not blows anyone lands.
        /// </summary>
        private void StealOnKill(DamageEntry entry, BattleUnit victim)
        {
            if (!entry.IsHit)
            {
                return;
            }

            if (PassiveFamily.Pickpockets(entry.Source.Definition.Passive))
            {
                Steal(entry.Source, victim);
            }

            foreach (BattleUnit thief in state.Units)
            {
                if (HitPassives.GangsUpWith(thief, entry.Source))
                {
                    Steal(thief, victim);
                }
            }
        }

        /// <summary>The thief steals gold (told for either team; only a player's pays out); a Cut and Run then slips into Stealth.</summary>
        private void Steal(BattleUnit thief, BattleUnit victim)
        {
            state.Emit(BattleEvent.Pickpocketed(state.Tick, thief.Id, victim.Id, SimulationRules.PICKPOCKET_GOLD));
            if (thief.Definition.Passive == UnitPassive.CutAndRun)
            {
                AddStatus(thief, thief, StatusKind.Stealth, SimulationRules.CUT_AND_RUN_STEALTH_TICKS);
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
                state.Emit(BattleEvent.Moved(state.Tick, target.Id, targetCell, casterCell, isForced: true));
            }

            swaps.Clear();
        }

        /// <summary>
        /// Each pushed unit still standing moves its rows away from its pusher's side (back: a team B unit toward higher rows, a
        /// team A unit toward lower ones; a pull goes the other way), one cell at a time while the next cell is on the board and
        /// empty. A charging Raider, or a unit immune to pushes, is not pushed. The move is announced like a step.
        /// </summary>
        private void ApplyPushes()
        {
            foreach (PushEntry entry in pushes)
            {
                BattleUnit target = entry.Target;
                if (!target.IsAlive || target.Hp <= 0 || target.IsCharging || Immunities.BlocksPush(state, target))
                {
                    continue;
                }

                int step = Math.Sign(entry.Rows) * (target.Team == Team.TeamB ? 1 : -1);
                Cell from = target.Cell;
                Cell to = from;
                for (int i = 0; i < Math.Abs(entry.Rows); i++)
                {
                    var next = new Cell(to.Column, to.Row + step);
                    if (!BattleGrid.IsInside(next) || !state.Grid.IsFree(next))
                    {
                        break;
                    }

                    to = next;
                }

                if (to != from)
                {
                    state.Grid.Move(target, to);
                    state.Emit(BattleEvent.Moved(state.Tick, target.Id, from, to, isForced: true));
                }
            }

            pushes.Clear();
        }

        /// <summary>
        /// A melee attacker whose basic attack hit a unit with Thorns (its own, a Thicket's next to it, or a Spear Wall shield's it held
        /// as the hit landed) takes the thorns damage: a fixed amount, which nothing mitigates. A Bramble Hide's Thorns hit every
        /// attacker, ranged attacks and moves included. Then the Thorns' own riders act (see <see cref="HitPassives.AfterThorns"/>).
        /// </summary>
        private void ReturnThorns(DamageEntry entry, AbilityRider shieldRider)
        {
            BattleUnit thorns = HitPassives.FindThorns(state, entry.Victim);
            int amount = thorns?.PassiveAmount ?? 0;
            if (thorns == null && shieldRider == AbilityRider.ShieldThorns && entry.Victim.IsAlive)
            {
                thorns = entry.Victim;
                amount = ShieldRiders.ThornsOf(entry.Victim.ShieldGiver);
            }

            if (amount <= 0)
            {
                return;
            }

            bool isMeleeAttack = entry.IsBasicAttack && entry.Source.Definition.AttackRange == 1;
            if (isMeleeAttack || PassiveFamily.ThornsHitEveryAttacker(thorns.Definition.Passive))
            {
                damages.Add(new DamageEntry(thorns, entry.Source, amount, false, DamageType.Physical, false, false, true, false, false, false));
                HitPassives.AfterThorns(this, thorns, entry.Source);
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
        /// returned damage and poison and burn pulses. The heal lands with the tick's other healing.
        /// </summary>
        private void HealLifestealSource(DamageEntry entry)
        {
            BattleUnit source = entry.Source;
            int healed = entry.Amount * (source.LifestealPercent + entry.LifestealPercent) / 100;
            if (source.IsAlive && healed > 0)
            {
                AddHeal(source, source, healed);
            }
        }

        /// <summary>Each cleansed unit still standing loses one effect (see <see cref="Cleanse.RemoveOne"/>), before the tick's healing lands.</summary>
        private void ApplyCleanses()
        {
            foreach (SwapEntry entry in cleanses)
            {
                if (entry.Target.Hp > 0)
                {
                    Cleanse.RemoveOne(state, entry.Source, entry.Target);
                }
            }

            cleanses.Clear();
        }

        /// <summary>Lights each queued fire on the cell its unit stands on now.</summary>
        private void ApplyCellFires()
        {
            foreach (CellFireEntry entry in cellFires)
            {
                BurningCells.Light(state, entry.Caster, entry.Side, entry.CellOf.Cell, entry.PerPulse);
            }

            cellFires.Clear();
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

                int overflow = received - Math.Max(restored, 0);
                if (entry.IsMove)
                {
                    ClericGrace.OnMoveOverflow(state, this, entry.Source, entry.Target, overflow);
                    HealRiders.OnMoveHeal(state, this, entry.Source, entry.Target, overflow);
                }
            }

            heals.Clear();
        }

        /// <summary>Healing a unit receives: halved once while it is poisoned, withered or under a healing cut. Shields are not healing and are never halved.</summary>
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
                ShieldRiders.OnShieldLanded(state, entry.Source, entry.Target);
            }

            shields.Clear();
        }

        private void ApplyStatuses()
        {
            for (int i = 0; i < delayedStatuses.Count; i++)
            {
                if (delayedStatuses[i].DueTick <= state.Tick)
                {
                    statuses.Add(delayedStatuses[i]);
                    delayedStatuses.RemoveAt(i--);
                }
            }

            foreach (StatusEntry entry in statuses)
            {
                if (entry.Target.Hp <= 0 || Immunities.BlocksStatus(state, entry.Target, entry.Kind))
                {
                    continue;
                }

                entry.Target.Status.Apply(entry.Kind, state.Tick, entry.Ticks);
                state.Emit(BattleEvent.StatusApplied(state.Tick, entry.Target.Id, entry.Source.Id, entry.Kind, entry.Ticks));
                if (entry.Kind == StatusKind.Chill)
                {
                    FrostbornChill.OnChillLanded(state, entry.Source, entry.Target);
                }
                else if (entry.Kind == StatusKind.Curse)
                {
                    entry.Target.Curser = entry.Source;
                }
                else if (entry.Kind == StatusKind.CleaveSpeed)
                {
                    entry.Target.CleaveSpeedPercent = entry.Percent;
                }
            }

            statuses.Clear();
        }

        private void ApplyPoisons()
        {
            foreach (DamageOverTimeEntry entry in poisons)
            {
                if (entry.Target.Hp <= 0)
                {
                    continue;
                }

                entry.Target.Poison.Start(entry.Source, entry.PerPulse, state.Tick);
                state.Emit(BattleEvent.PoisonApplied(state.Tick, entry.Target.Id, entry.Source.Id, entry.Target.Poison.Duration));
            }

            poisons.Clear();
        }

        /// <summary>Empties each drained unit's mana, when it is still standing.</summary>
        private void ApplyManaDrains()
        {
            foreach (SwapEntry entry in manaDrains)
            {
                if (entry.Target.Hp > 0)
                {
                    GearEffects.ChangeMana(state, entry.Target, -entry.Target.Mana);
                }
            }

            manaDrains.Clear();
        }

        private void ApplyBurns()
        {
            foreach (DamageOverTimeEntry entry in burns)
            {
                if (entry.Target.Hp <= 0)
                {
                    continue;
                }

                entry.Target.Burn.Refresh(entry.Source, entry.PerPulse, state.Tick);
                state.Emit(BattleEvent.BurnApplied(state.Tick, entry.Target.Id, entry.Source.Id, entry.Target.Burn.Duration));
            }

            burns.Clear();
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
                bool isExecute, bool isPoison, bool isBurn = false, bool isSplash = false, int lifestealPercent = 0, bool isFinishing = false, bool isShared = false)
            {
                IsShared = isShared;
                LifestealPercent = lifestealPercent;
                IsFinishing = isFinishing;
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
                IsBurn = isBurn;
                IsSplash = isSplash;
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
            public bool IsBurn { get; }

            /// <summary>A Mirrorblade's splash: not a hit.</summary>
            public bool IsSplash { get; }

            /// <summary>A Curse Link's share of a Cursed unit's damage: not a hit, and never shared again.</summary>
            public bool IsShared { get; }

            /// <summary>The share of this damage a move's lifesteal heals its source, in percent; 0 for anything but such a move.</summary>
            public int LifestealPercent { get; }

            /// <summary>An Execute's finishing blow: it deals the victim's HP and shield as it lands, and nothing guards, ignores or doubles it.</summary>
            public bool IsFinishing { get; }

            /// <summary>A poison or burn pulse: not a hit.</summary>
            public bool IsPulse => IsPoison || IsBurn;

            /// <summary>An attack or move hit: not Thorns, a pulse, a splash or a Curse Link's share.</summary>
            public bool IsHit => !IsThorns && !IsPulse && !IsSplash && !IsShared;
        }

        private readonly struct HealEntry
        {
            public HealEntry(BattleUnit source, BattleUnit target, int amount, bool isMove)
            {
                Source = source;
                Target = target;
                Amount = amount;
                IsMove = isMove;
            }

            public BattleUnit Source { get; }
            public BattleUnit Target { get; }
            public int Amount { get; }

            /// <summary>A move's heal, which a Cleric's overflow acts on.</summary>
            public bool IsMove { get; }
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

        private readonly struct DamageOverTimeEntry
        {
            public DamageOverTimeEntry(BattleUnit source, BattleUnit target, int perPulse)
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

        /// <summary>A push of the target by this many rows (negative: a pull).</summary>
        private readonly struct PushEntry
        {
            public PushEntry(BattleUnit target, int rows)
            {
                Target = target;
                Rows = rows;
            }

            public BattleUnit Target { get; }
            public int Rows { get; }
        }

        /// <summary>A swap between the source and its target, or a mana drain of the target by the source.</summary>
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

        /// <summary>A fire a move lit: the caster, its side as it cast, the unit whose cell burns (read when the fire lands) and the burn's damage per pulse.</summary>
        private readonly struct CellFireEntry
        {
            public CellFireEntry(BattleUnit caster, Team side, BattleUnit cellOf, int perPulse)
            {
                Caster = caster;
                Side = side;
                CellOf = cellOf;
                PerPulse = perPulse;
            }

            public BattleUnit Caster { get; }
            public Team Side { get; }
            public BattleUnit CellOf { get; }
            public int PerPulse { get; }
        }

        private readonly struct StatusEntry
        {
            public StatusEntry(BattleUnit source, BattleUnit target, StatusKind kind, int ticks, int dueTick, int percent = 0)
            {
                Source = source;
                Target = target;
                Kind = kind;
                Ticks = ticks;
                DueTick = dueTick;
                Percent = percent;
            }

            /// <summary>A Cleave speed's percent faster; 0 for every other status.</summary>
            public int Percent { get; }

            public BattleUnit Source { get; }
            public BattleUnit Target { get; }
            public StatusKind Kind { get; }
            public int Ticks { get; }

            /// <summary>The tick its statuses land with; a delayed status waits for it.</summary>
            public int DueTick { get; }
        }
    }
}
