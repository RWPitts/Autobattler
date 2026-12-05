namespace Autobattler.Simulation
{
    /// <summary>
    /// Feyborn (2): each Feyborn unit ignores the first hit that would damage it, once a fight; poison and burn pulses and Thorns
    /// don't use it up. (4): the unit whose hit was ignored is Charmed for a while: it can't attack or cast, but still moves.
    /// </summary>
    internal static class FeybornGlamour
    {
        /// <summary>True when the victim ignores this hit: the ignore is spent and told, and the hit must not land at all.</summary>
        public static bool TryIgnore(BattleState state, PendingEffects pending, BattleUnit source, BattleUnit victim, int amount)
        {
            if (amount <= 0 || victim.HitIgnoreSpent || victim.Hp <= 0 || !state.HasOriginTrait(victim, UnitOrigin.Feyborn, TraitRules.ORIGIN_SMALL))
            {
                return false;
            }

            victim.HitIgnoreSpent = true;
            state.Emit(BattleEvent.HitIgnored(state.Tick, victim.Id, source.Id));
            if (source.Team != victim.Team && state.TraitsOf(victim.Team).HasOrigin(UnitOrigin.Feyborn, TraitRules.ORIGIN_FULL))
            {
                pending.AddStatus(victim, source, StatusKind.Charm, TraitRules.FEYBORN_CHARM_TICKS);
            }

            return true;
        }
    }
}
