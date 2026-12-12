namespace Autobattler.Simulation
{
    /// <summary>
    /// Twin Cast (Wizard capstone): its move fires a second time at <see cref="SimulationRules.TWIN_CAST_POWER_PERCENT"/> power.
    /// After a cast its mana fills again, so it casts the second firing at its next action, like a recast; the second firing's
    /// amounts and status durations are cut (see <see cref="AbilitySystem"/>) and it fires no third time. A mana-blocked Wizard
    /// gets no second firing. A Rime Burst's second burst is in <see cref="RimeBursts"/>.
    /// </summary>
    internal static class TwinCast
    {
        /// <summary>True when this cast is the second firing; it uses up the waiting second firing.</summary>
        public static bool TakeSecondFiring(BattleUnit caster)
        {
            bool isSecondFiring = caster.IsTwinCastReady;
            caster.IsTwinCastReady = false;
            return isSecondFiring;
        }

        /// <summary>After a Twin Cast's first firing, fills its mana for the second.</summary>
        public static void ReadySecondFiring(BattleState state, BattleUnit caster)
        {
            if (!caster.HasCapstone(ClassCapstone.TwinCast))
            {
                return;
            }

            caster.FillMana(state.Tick);
            if (caster.IsManaFull)
            {
                caster.IsTwinCastReady = true;
                state.Emit(BattleEvent.CapstoneFired(state.Tick, caster.Id, BattleEvent.NO_UNIT, ClassCapstone.TwinCast));
                state.Emit(BattleEvent.ManaChanged(state.Tick, caster.Id, caster.Mana));
            }
        }
    }
}
