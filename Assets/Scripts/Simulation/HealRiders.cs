namespace Autobattler.Simulation
{
    /// <summary>
    /// The riders that act as a move's heal lands on an ally (see <see cref="AbilityRider"/>): Quickening hastes it, Hold On keeps it
    /// from dropping below 1 HP for a while, and Smite sends the heal's overhealing into the enemy nearest it as magic damage. The
    /// haste and Hold On land with the tick's statuses; the smite lands with the next tick's damage.
    /// </summary>
    internal static class HealRiders
    {
        private const int ANY_DISTANCE = SimulationRules.COLUMNS + SimulationRules.ROWS;

        public static void OnMoveHeal(BattleState state, PendingEffects pending, BattleUnit healer, BattleUnit healed, int overflow)
        {
            AbilityDefinition move = healer.Ability;
            if (move == null || healed.Hp <= 0 || healed.Team != healer.Team)
            {
                return;
            }

            switch (move.Rider)
            {
                case AbilityRider.Quickening:
                    pending.AddStatus(healer, healed, StatusKind.Haste, SimulationRules.QUICKENING_HASTE_TICKS);
                    break;
                case AbilityRider.HoldOn:
                    pending.AddStatus(healer, healed, StatusKind.HoldOn, move.RiderAmount);
                    break;
                case AbilityRider.OverhealSmite:
                    Smite(state, pending, healer, healed, overflow);
                    break;
            }
        }

        private static void Smite(BattleState state, PendingEffects pending, BattleUnit healer, BattleUnit healed, int overflow)
        {
            BattleUnit enemy = overflow > 0 ? NearestEnemy.Besides(state, healed, healed, ANY_DISTANCE) : null;
            if (enemy != null)
            {
                pending.AddDamage(healer, enemy, overflow, DamageType.Magic, false);
            }
        }
    }
}
