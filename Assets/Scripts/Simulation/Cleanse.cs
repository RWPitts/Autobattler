namespace Autobattler.Simulation
{
    /// <summary>
    /// A cleanse frees a unit at once from stun, root, freeze and poison (the poison's half healing goes with it), each with
    /// its ended event. Cleansing Halo's shields cleanse (see <see cref="ShieldRiders"/>).
    /// </summary>
    internal static class Cleanse
    {
        private static readonly StatusKind[] CLEANSED = { StatusKind.Stun, StatusKind.Root, StatusKind.Freeze };

        public static void Apply(BattleState state, BattleUnit unit)
        {
            foreach (StatusKind kind in CLEANSED)
            {
                EndStatus(state, unit, kind);
            }

            if (unit.Poison.End(state.Tick))
            {
                state.Emit(BattleEvent.PoisonEnded(state.Tick, unit.Id));
            }
        }

        /// <summary>Ends the status now, with its StatusEnded event, if the unit has it.</summary>
        public static void EndStatus(BattleState state, BattleUnit unit, StatusKind kind)
        {
            if (unit.Status.End(kind, state.Tick))
            {
                state.Emit(BattleEvent.StatusEnded(state.Tick, unit.Id, kind));
            }
        }
    }
}
