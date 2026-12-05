namespace Autobattler.Simulation
{
    /// <summary>
    /// Fires ability gear pieces. <see cref="Check"/> runs at the end of every tick, after deaths resolve: it reads the
    /// tick's events in order, the ones it adds itself included, and fires each living wearer's pieces whose trigger
    /// matches and whose cooldown is over; then the below-half-HP pieces. <see cref="CheckFightStart"/> fires the fight-start
    /// pieces once, before the first tick. A piece's target is the cast's target for a cast, and the wearer's current target
    /// for every other trigger. <see cref="GearEffects"/> applies what it does.
    /// </summary>
    internal static class GearTriggers
    {
        /// <summary>Fires every living wearer's fight-start pieces; what they queue lands with tick 0's effects.</summary>
        public static void CheckFightStart(BattleState state, PendingEffects pending)
        {
            foreach (BattleUnit wearer in state.Units)
            {
                if (!IsUp(wearer))
                {
                    continue;
                }

                foreach (GearSlot slot in wearer.GearSlots)
                {
                    if (slot.Ability.Trigger == GearTrigger.FightStart)
                    {
                        Fire(state, pending, wearer, slot, wearer.Target);
                    }
                }
            }
        }

        public static void Check(BattleState state, PendingEffects pending, int fromEventIndex)
        {
            if (!AnyoneWearsAbilityGear(state))
            {
                return;
            }

            for (int i = fromEventIndex; i < state.Events.Count; i++)
            {
                BattleEvent battleEvent = state.Events[i];
                foreach (BattleUnit wearer in state.Units)
                {
                    if (!IsUp(wearer))
                    {
                        continue;
                    }

                    foreach (GearSlot slot in wearer.GearSlots)
                    {
                        if (slot.IsReady(state.Tick) && Matches(state, wearer, slot.Ability.Trigger, battleEvent, out BattleUnit target))
                        {
                            Fire(state, pending, wearer, slot, target);
                        }
                    }
                }
            }

            CheckBelowHalfHp(state, pending);
        }

        private static void CheckBelowHalfHp(BattleState state, PendingEffects pending)
        {
            foreach (BattleUnit wearer in state.Units)
            {
                if (!IsUp(wearer) || wearer.Hp * 2 >= wearer.MaxHp)
                {
                    continue;
                }

                foreach (GearSlot slot in wearer.GearSlots)
                {
                    if (slot.Ability.Trigger == GearTrigger.FirstBelowHalfHp && !slot.HasFired)
                    {
                        Fire(state, pending, wearer, slot, wearer.Target);
                    }
                }
            }
        }

        /// <summary>
        /// Fires the piece unless its effect has nothing to act on; then it neither fires nor starts its cooldown. An arc's
        /// GearFired carries the jump from the target's cell to its victim's.
        /// </summary>
        private static void Fire(BattleState state, PendingEffects pending, BattleUnit wearer, GearSlot slot, BattleUnit target)
        {
            GearEffect effect = slot.Ability.Effect;
            if (!GearEffects.CanFire(state, wearer, effect, target, out BattleUnit other))
            {
                return;
            }

            slot.Fire(state.Tick);
            bool isArc = effect == GearEffect.ArcFromTarget;
            state.Emit(BattleEvent.GearFired(state.Tick, wearer.Id, other?.Id ?? BattleEvent.NO_UNIT, slot.Index,
                isArc ? target.Cell : default, isArc ? other.Cell : default));
            GearEffects.Apply(state, pending, wearer, slot.Ability, other);
        }

        private static bool Matches(BattleState state, BattleUnit wearer, GearTrigger trigger, BattleEvent battleEvent, out BattleUnit target)
        {
            target = wearer.Target;
            switch (trigger)
            {
                case GearTrigger.MoveFires:
                    if (battleEvent.Type == BattleEventType.Cast && battleEvent.UnitId == wearer.Id)
                    {
                        target = battleEvent.OtherUnitId == BattleEvent.NO_UNIT ? null : state.Units[battleEvent.OtherUnitId];
                        return true;
                    }

                    return PassiveActed(wearer, battleEvent);
                case GearTrigger.LandsKill:
                    return battleEvent.Type == BattleEventType.Died && state.Units[battleEvent.UnitId].KilledBy == wearer;
                case GearTrigger.AdjacentAllyFalls:
                    return battleEvent.Type == BattleEventType.Died && IsAdjacentAlly(wearer, state.Units[battleEvent.UnitId]);
                case GearTrigger.GainsShield:
                    return battleEvent.Type == BattleEventType.ShieldApplied && battleEvent.UnitId == wearer.Id;
                default:
                    return false;
            }
        }

        /// <summary>
        /// True when the event is the wearer's passive acting: the move of a unit without an ability to cast. A promotion branch
        /// acts as its base passive does (a Shadow Flank's backstab, not its charge).
        /// </summary>
        private static bool PassiveActed(BattleUnit wearer, BattleEvent e)
        {
            UnitPassive passive = wearer.Definition.Passive;
            switch (passive)
            {
                case UnitPassive.Guard:
                case UnitPassive.Sentinel:
                case UnitPassive.Warden:
                case UnitPassive.Bulwark:
                case UnitPassive.Rampart:
                    return e.Type == BattleEventType.Guarded && e.UnitId == wearer.Id;
            }

            if (PassiveFamily.HasThorns(passive))
            {
                return e.Type == BattleEventType.Damaged && e.IsThorns && e.OtherUnitId == wearer.Id;
            }

            if (PassiveFamily.Wards(passive))
            {
                return e.Type == BattleEventType.Saved && e.OtherUnitId == wearer.Id && !e.IsHollowSave;
            }

            if (PassiveFamily.Rages(passive))
            {
                return e.Type == BattleEventType.RageStarted && e.UnitId == wearer.Id;
            }

            if (PassiveFamily.Backstabs(passive))
            {
                return e.Type == BattleEventType.Damaged && e.IsBackstab && e.OtherUnitId == wearer.Id;
            }

            if (PassiveFamily.HasDeadeye(passive))
            {
                return e.Type == BattleEventType.Damaged && e.IsExecute && e.OtherUnitId == wearer.Id;
            }

            if (PassiveFamily.Bursts(passive))
            {
                return e.Type == BattleEventType.StatusApplied && e.Status == StatusKind.Freeze && e.OtherUnitId == wearer.Id;
            }

            if (PassiveFamily.Charges(passive))
            {
                return e.Type == BattleEventType.ChargeEnded && e.UnitId == wearer.Id;
            }

            return PassiveFamily.Pickpockets(passive) && e.Type == BattleEventType.Pickpocketed && e.UnitId == wearer.Id;
        }

        private static bool IsAdjacentAlly(BattleUnit wearer, BattleUnit fallen)
        {
            return fallen != wearer && fallen.Team == wearer.Team && BattleGrid.Distance(wearer.Cell, fallen.Cell) <= 1;
        }

        private static bool AnyoneWearsAbilityGear(BattleState state)
        {
            foreach (BattleUnit unit in state.Units)
            {
                if (unit.GearSlots.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsUp(BattleUnit unit)
        {
            return unit != null && unit.IsAlive && unit.Hp > 0;
        }
    }
}
