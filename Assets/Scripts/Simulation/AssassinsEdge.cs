namespace Autobattler.Simulation
{
    /// <summary>
    /// Assassin's Edge (Rogue capstone): the Rogue's hits (its basic attacks and its move) skip Guard and the victim's shield, which
    /// stays untouched, and an enemy they bring to 0 HP can't be saved: no Hold On, Death Ward, Undying Rage or Last Stand. Poison
    /// and burn pulses are not hits and follow the normal rules (see <see cref="PendingEffects"/>).
    /// </summary>
    internal static class AssassinsEdge
    {
        public static bool Has(BattleUnit source)
        {
            return source != null && source.HasCapstone(ClassCapstone.AssassinsEdge);
        }

        /// <summary>The source's hit of <paramref name="amount"/> on the victim is about to land: an Assassin's Edge that skips something tells it.</summary>
        public static void TellSkip(BattleState state, BattleUnit source, BattleUnit victim, int amount)
        {
            if (Has(source) && Skips(state, victim, amount))
            {
                state.Emit(BattleEvent.CapstoneFired(state.Tick, source.Id, victim.Id, ClassCapstone.AssassinsEdge));
            }
        }

        /// <summary>Whether the hit skips what would have applied: a Guard, a shield, or a save from the blow that drops the victim.</summary>
        private static bool Skips(BattleState state, BattleUnit victim, int amount)
        {
            if (victim.Shield > 0 || PassiveRules.FindGuard(state, victim) != null)
            {
                return true;
            }

            bool wouldFall = amount > 0 && victim.Hp > 0 && victim.Hp - amount <= 0;
            return wouldFall && (victim.Status.IsActive(StatusKind.HoldOn, state.Tick) || DeathWards.IsReady(state, victim) || LastStand.IsReady(state, victim));
        }
    }
}
