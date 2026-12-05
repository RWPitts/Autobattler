namespace Autobattler.Simulation
{
    /// <summary>
    /// Cleric (2): healing past full HP from a Cleric's move becomes a shield on the healed ally, from the Cleric. (3): the same
    /// overflow also heals the next most-hurt living ally at once, and that heal overflows no further. Aura, lifesteal and gear
    /// heals are not the move. A move whose overflow rider already shielded (see <see cref="AbilityRider.OverflowShield"/>) gets
    /// nothing more from here.
    /// </summary>
    internal static class ClericGrace
    {
        /// <summary>The move's heal on <paramref name="healed"/> left <paramref name="overflow"/> unused; the shield and the second heal land now.</summary>
        public static void OnMoveOverflow(BattleState state, PendingEffects pending, BattleUnit cleric, BattleUnit healed, int overflow)
        {
            if (overflow <= 0 || healed.Hp <= 0 || !state.HasClassTrait(cleric, ClassIds.CLERIC, TraitRules.CLASS_SMALL))
            {
                return;
            }

            healed.AddShield(overflow, state.Tick, cleric);
            state.Emit(BattleEvent.ShieldApplied(state.Tick, healed.Id, cleric.Id, overflow));

            BattleUnit next = state.HasClassTrait(cleric, ClassIds.CLERIC, TraitRules.CLASS_FULL) ? Targeting.FindMostHurtAllyBesides(state, cleric, healed) : null;
            if (next != null)
            {
                pending.HealNow(cleric, next, overflow);
            }
        }
    }
}
