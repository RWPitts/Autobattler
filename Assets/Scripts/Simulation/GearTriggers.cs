namespace Autobattler.Simulation
{
    /// <summary>
    /// Fires ability gear pieces. <see cref="Check"/> runs at the end of every tick, after deaths resolve: it reads the
    /// tick's events in order, the ones it adds itself included, and fires each living wearer's pieces whose trigger
    /// matches and whose cooldown is over; then the below-half-HP pieces. A piece's target is the cast's target for a
    /// cast, and the wearer's current target for every other trigger. <see cref="GearEffects"/> applies what it does.
    /// </summary>
    internal static class GearTriggers
    {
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

        /// <summary>Fires the piece unless its effect needs a unit that isn't there; then it neither fires nor starts its cooldown.</summary>
        private static void Fire(BattleState state, PendingEffects pending, BattleUnit wearer, GearSlot slot, BattleUnit target)
        {
            GearEffect effect = slot.Ability.Effect;
            BattleUnit other = GearEffects.FindOther(state, wearer, effect, target);
            if (GearEffects.NeedsOther(effect) && other == null)
            {
                return;
            }

            slot.Fire(state.Tick);
            state.Emit(BattleEvent.GearFired(state.Tick, wearer.Id, other?.Id ?? BattleEvent.NO_UNIT, slot.Index));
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
                default:
                    return false;
            }
        }

        /// <summary>True when the event is the wearer's passive acting: the move of a unit without an ability to cast.</summary>
        private static bool PassiveActed(BattleUnit wearer, BattleEvent e)
        {
            switch (wearer.Definition.Passive)
            {
                case UnitPassive.Guard:
                case UnitPassive.Sentinel:
                case UnitPassive.Warden:
                case UnitPassive.Bulwark:
                case UnitPassive.Rampart:
                    return e.Type == BattleEventType.Guarded && e.UnitId == wearer.Id;
                case UnitPassive.Thorns:
                    return e.Type == BattleEventType.Damaged && e.IsThorns && e.OtherUnitId == wearer.Id;
                case UnitPassive.DeathWard:
                    return e.Type == BattleEventType.Saved && e.OtherUnitId == wearer.Id;
                case UnitPassive.Rage:
                    return e.Type == BattleEventType.RageStarted && e.UnitId == wearer.Id;
                case UnitPassive.Backstab:
                    return e.Type == BattleEventType.Damaged && e.IsBackstab && e.OtherUnitId == wearer.Id;
                case UnitPassive.Deadeye:
                    return e.Type == BattleEventType.Damaged && e.IsExecute && e.OtherUnitId == wearer.Id;
                case UnitPassive.RimBurst:
                    return e.Type == BattleEventType.StatusApplied && e.Status == StatusKind.Freeze && e.OtherUnitId == wearer.Id;
                case UnitPassive.Flank:
                    return e.Type == BattleEventType.ChargeEnded && e.UnitId == wearer.Id;
                case UnitPassive.Pickpocket:
                    return e.Type == BattleEventType.Pickpocketed && e.UnitId == wearer.Id;
                default:
                    return false;
            }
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
