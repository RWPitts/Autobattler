namespace Autobattler.Simulation
{
    /// <summary>
    /// A cleanse frees a unit at once from stun, root, freeze and poison (the poison's half healing goes with it), each with
    /// its ended event, then one Cleansed event if it removed something. Cleansing Halo's shields cleanse (see <see cref="ShieldRiders"/>).
    /// </summary>
    internal static class Cleanse
    {
        private static readonly StatusKind[] CLEANSED = { StatusKind.Stun, StatusKind.Root, StatusKind.Freeze };
        private static readonly StatusKind[] CLEANSED_ONE_AT_A_TIME = { StatusKind.Stun, StatusKind.Freeze, StatusKind.Root };

        /// <summary>Frees <paramref name="unit"/> of every effect a cleanse removes; <paramref name="source"/> is the unit that cleanses it.</summary>
        public static void Apply(BattleState state, BattleUnit source, BattleUnit unit)
        {
            bool removedSomething = false;
            foreach (StatusKind kind in CLEANSED)
            {
                removedSomething |= EndStatus(state, unit, kind);
            }

            removedSomething |= EndPoison(state, unit);
            if (removedSomething)
            {
                state.Emit(BattleEvent.Cleansed(state.Tick, unit.Id, source.Id));
            }
        }

        /// <summary>
        /// Mend's cleanse: frees the unit of ONE effect, the first it has of stun, freeze, root, poison (each with its ended event, then a
        /// Cleansed event). A burn stays. Returns whether something was removed.
        /// </summary>
        public static bool RemoveOne(BattleState state, BattleUnit source, BattleUnit unit)
        {
            bool removed = false;
            foreach (StatusKind kind in CLEANSED_ONE_AT_A_TIME)
            {
                if (EndStatus(state, unit, kind))
                {
                    removed = true;
                    break;
                }
            }

            removed = removed || EndPoison(state, unit);
            if (removed)
            {
                state.Emit(BattleEvent.Cleansed(state.Tick, unit.Id, source.Id));
            }

            return removed;
        }

        /// <summary>Ends the status now, with its StatusEnded event, if the unit has it; true if it did.</summary>
        public static bool EndStatus(BattleState state, BattleUnit unit, StatusKind kind)
        {
            if (!unit.Status.End(kind, state.Tick))
            {
                return false;
            }

            state.Emit(BattleEvent.StatusEnded(state.Tick, unit.Id, kind));
            return true;
        }

        private static bool EndPoison(BattleState state, BattleUnit unit)
        {
            if (!unit.Poison.End(state.Tick))
            {
                return false;
            }

            state.Emit(BattleEvent.PoisonEnded(state.Tick, unit.Id));
            return true;
        }
    }
}
