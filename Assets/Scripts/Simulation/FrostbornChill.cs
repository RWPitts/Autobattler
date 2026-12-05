namespace Autobattler.Simulation
{
    /// <summary>
    /// Frostborn (2): an enemy whose hit damages a Frostborn unit is Chilled (slower attacks, see
    /// <see cref="BattleUnit.AttackIntervalAt"/>); a new Chill refreshes the time. (4): the Chill that makes
    /// <see cref="TraitRules.FROSTBORN_CHILLS_TO_FREEZE"/> in a row freezes the unit. The count starts over after that freeze
    /// and whenever the Chill wears off.
    /// </summary>
    internal static class FrostbornChill
    {
        /// <summary>A hit from <paramref name="source"/> damaged <paramref name="hurt"/>: a Frostborn unit with the trait chills it, landing with the tick's statuses.</summary>
        public static void OnHit(BattleState state, PendingEffects pending, BattleUnit source, BattleUnit hurt)
        {
            if (source.Team != hurt.Team && state.HasOriginTrait(hurt, UnitOrigin.Frostborn, TraitRules.ORIGIN_SMALL))
            {
                pending.AddStatus(hurt, source, StatusKind.Chill, TraitRules.CHILL_TICKS);
            }
        }

        /// <summary>A Chill from <paramref name="chiller"/> just landed: counts it, and with Frostborn (4) on the chiller's team the last one of a row freezes the target at once.</summary>
        public static void OnChillLanded(BattleState state, BattleUnit chiller, BattleUnit target)
        {
            target.ChillsInARow++;
            if (target.ChillsInARow < TraitRules.FROSTBORN_CHILLS_TO_FREEZE
                || !state.TraitsOf(chiller.Team).HasOrigin(UnitOrigin.Frostborn, TraitRules.ORIGIN_FULL))
            {
                return;
            }

            target.ChillsInARow = 0;
            target.Status.Apply(StatusKind.Freeze, state.Tick, TraitRules.FROSTBORN_FREEZE_TICKS);
            state.Emit(BattleEvent.StatusApplied(state.Tick, target.Id, chiller.Id, StatusKind.Freeze, TraitRules.FROSTBORN_FREEZE_TICKS));
        }
    }
}
