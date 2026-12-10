namespace Autobattler.Simulation
{
    /// <summary>
    /// Who keeps a unit up when a blow would kill it, and what the save does next. A Death Ward saves the first ally of its team
    /// that would fall, once a fight (a Guardian Spirit only an ally in its back row); a Martyr's Grace also saves each ally next
    /// to it once; an Undying Rage saves itself once while raging.
    /// </summary>
    internal static class DeathWards
    {
        /// <summary>
        /// The unit whose save keeps the victim up at 1 HP, spent by this call; null when none is ready. The victim's own Undying
        /// Rage goes first, then a Martyr's Grace next to it, then the first (lowest id) Death Ward that covers it, so a team keeps
        /// its widest ward for last.
        /// </summary>
        public static BattleUnit TrySpend(BattleState state, BattleUnit victim)
        {
            if (IsUndyingRageReady(victim))
            {
                victim.PassiveSpent = true;
                return victim;
            }

            foreach (BattleUnit ward in state.Units)
            {
                if (IsGraceReady(ward, victim))
                {
                    ward.PassiveSeen.Add(victim.Id);
                    return ward;
                }
            }

            foreach (BattleUnit ward in state.Units)
            {
                if (IsWardReady(ward, victim))
                {
                    ward.PassiveSpent = true;
                    return ward;
                }
            }

            return null;
        }

        /// <summary>Whether a save would keep the victim up, without spending it.</summary>
        public static bool IsReady(BattleState state, BattleUnit victim)
        {
            if (IsUndyingRageReady(victim))
            {
                return true;
            }

            foreach (BattleUnit ward in state.Units)
            {
                if (IsGraceReady(ward, victim) || IsWardReady(ward, victim))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// After a save: a Sanctify shields the saved ally for its ward's amount; a Retribution Ward stuns every enemy next to it; a
        /// Spirit Rebuke charms the enemy whose blow it stopped and pushes it 1 cell back (the push lands with the next tick's
        /// pushes); a Last Rites fills the saved ally's mana.
        /// </summary>
        public static void ApplyRiders(BattleState state, PendingEffects pending, BattleUnit ward, BattleUnit saved, BattleUnit blocked)
        {
            switch (ward.Definition.Passive)
            {
                case UnitPassive.Sanctify:
                    pending.AddShield(ward, saved, ward.PassiveAmount);
                    break;
                case UnitPassive.RetributionWard:
                    StunNeighbours(state, pending, ward, saved);
                    break;
                case UnitPassive.SpiritRebuke:
                    Rebuke(pending, ward, saved, blocked);
                    break;
                case UnitPassive.LastRites:
                    FillMana(state, saved);
                    break;
            }
        }

        private static void StunNeighbours(BattleState state, PendingEffects pending, BattleUnit ward, BattleUnit saved)
        {
            foreach (BattleUnit enemy in state.Units)
            {
                if (enemy.Team != saved.Team && enemy.IsAlive && enemy.Hp > 0 && BattleGrid.Distance(enemy.Cell, saved.Cell) <= 1)
                {
                    pending.AddStatus(ward, enemy, StatusKind.Stun, SimulationRules.PASSIVE_STUN_TICKS);
                }
            }
        }

        private static void Rebuke(PendingEffects pending, BattleUnit ward, BattleUnit saved, BattleUnit blocked)
        {
            if (blocked.Team == saved.Team || !blocked.IsAlive || blocked.Hp <= 0)
            {
                return;
            }

            pending.AddStatus(ward, blocked, StatusKind.Charm, SimulationRules.SPIRIT_REBUKE_CHARM_TICKS);
            pending.AddPush(ward, blocked);
        }

        private static void FillMana(BattleState state, BattleUnit saved)
        {
            if (saved.Ability == null)
            {
                return;
            }

            saved.FillMana(state.Tick);
            state.Emit(BattleEvent.ManaChanged(state.Tick, saved.Id, saved.Mana));
        }

        private static bool IsUndyingRageReady(BattleUnit victim)
        {
            return victim.Definition.Passive == UnitPassive.UndyingRage && victim.IsEnraged && !victim.PassiveSpent;
        }

        /// <summary>A Martyr's Grace next to the victim that hasn't saved it yet.</summary>
        private static bool IsGraceReady(BattleUnit ward, BattleUnit victim)
        {
            return IsReadyAlly(ward, victim) && ward != victim && PassiveFamily.WardsNeighbours(ward.Definition.Passive)
                && BattleGrid.Distance(ward.Cell, victim.Cell) <= 1 && !ward.PassiveSeen.Contains(victim.Id);
        }

        private static bool IsWardReady(BattleUnit ward, BattleUnit victim)
        {
            return IsReadyAlly(ward, victim) && PassiveFamily.Wards(ward.Definition.Passive) && !ward.PassiveSpent && Covers(ward, victim);
        }

        private static bool IsReadyAlly(BattleUnit ward, BattleUnit victim)
        {
            return ward.Team == victim.Team && ward.IsAlive && ward.Hp > 0;
        }

        /// <summary>Whether a Death Ward covers the victim: any ally of its team (itself included), or for a Guardian Spirit one in its team's back row.</summary>
        private static bool Covers(BattleUnit ward, BattleUnit victim)
        {
            return !PassiveFamily.WardsBackRow(ward.Definition.Passive) || BackRowWatch.IsInBackRow(victim.Team, victim.Cell);
        }
    }
}
