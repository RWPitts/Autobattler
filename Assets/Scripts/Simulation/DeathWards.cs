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
            if (victim.Definition.Passive == UnitPassive.UndyingRage && victim.IsEnraged && !victim.PassiveSpent)
            {
                victim.PassiveSpent = true;
                return victim;
            }

            foreach (BattleUnit ward in state.Units)
            {
                if (IsReadyAlly(ward, victim) && ward != victim && PassiveFamily.WardsNeighbours(ward.Definition.Passive)
                    && BattleGrid.Distance(ward.Cell, victim.Cell) <= 1 && ward.PassiveSeen.Add(victim.Id))
                {
                    return ward;
                }
            }

            foreach (BattleUnit ward in state.Units)
            {
                if (IsReadyAlly(ward, victim) && PassiveFamily.Wards(ward.Definition.Passive) && !ward.PassiveSpent && Covers(ward, victim))
                {
                    ward.PassiveSpent = true;
                    return ward;
                }
            }

            return null;
        }

        /// <summary>After a save: a Sanctify shields the saved ally for its ward's amount; a Retribution Ward stuns every enemy next to it.</summary>
        public static void ApplyRiders(BattleState state, PendingEffects pending, BattleUnit ward, BattleUnit saved)
        {
            if (ward.Definition.Passive == UnitPassive.Sanctify)
            {
                pending.AddShield(ward, saved, ward.PassiveAmount);
            }

            if (ward.Definition.Passive != UnitPassive.RetributionWard)
            {
                return;
            }

            foreach (BattleUnit enemy in state.Units)
            {
                if (enemy.Team != saved.Team && enemy.IsAlive && enemy.Hp > 0 && BattleGrid.Distance(enemy.Cell, saved.Cell) <= 1)
                {
                    pending.AddStatus(ward, enemy, StatusKind.Stun, SimulationRules.PASSIVE_STUN_TICKS);
                }
            }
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
