namespace Autobattler.Simulation
{
    /// <summary>
    /// What a Raider's charge sets off as it starts and ends: a Silent Raid is in Stealth while it charges and for a while after,
    /// a Battle Charge hastes every ally in its lane, and an Edge Ambush chills every enemy in the edge lane it charges down.
    /// </summary>
    internal static class ChargeRiders
    {
        /// <summary>The charge's first step was just taken; statuses queued here land with the tick's effects.</summary>
        public static void OnStarted(BattleState state, PendingEffects pending, BattleUnit unit)
        {
            switch (unit.Definition.Passive)
            {
                case UnitPassive.SilentRaid:
                    Immunities.TryApplyNow(state, unit, unit, StatusKind.Stealth, SimulationRules.MAX_TICKS);
                    break;
                case UnitPassive.BattleCharge:
                    GearEffects.HasteLane(state, pending, unit, SimulationRules.BATTLE_CHARGE_HASTE_TICKS);
                    break;
                case UnitPassive.EdgeAmbush:
                    ChillLane(state, pending, unit);
                    break;
            }
        }

        /// <summary>A charge that had started just ended: a Silent Raid's Stealth now lasts only a while longer.</summary>
        public static void OnEnded(BattleState state, BattleUnit unit)
        {
            if (unit.Definition.Passive == UnitPassive.SilentRaid && unit.IsAlive)
            {
                Cleanse.EndStatus(state, unit, StatusKind.Stealth);
                Immunities.TryApplyNow(state, unit, unit, StatusKind.Stealth, SimulationRules.SILENT_RAID_STEALTH_TICKS);
            }
        }

        private static void ChillLane(BattleState state, PendingEffects pending, BattleUnit unit)
        {
            foreach (BattleUnit enemy in state.Units)
            {
                if (enemy.IsAlive && enemy.Hp > 0 && enemy.Team != unit.Team && enemy.Cell.Column == unit.ChargeColumn)
                {
                    pending.AddStatus(unit, enemy, StatusKind.Chill, SimulationRules.EDGE_AMBUSH_CHILL_TICKS);
                }
            }
        }
    }
}
