namespace Autobattler.Simulation
{
    /// <summary>
    /// Asks who each unit would pick as its first target when a fight starts, without playing the fight. It builds the
    /// same starting state a fight does and calls the same <see cref="Targeting"/> the engine calls on its first tick,
    /// so a preview can never disagree with the fight. Only that first pick is told: nothing about what happens next.
    /// </summary>
    public static class FirstTargets
    {
        /// <summary>No unit to target (the other team is empty).</summary>
        public const int NONE = -1;

        /// <summary>
        /// The first target of every unit, as unit ids (team A's placements in order, then team B's, as in a fight):
        /// element i is the id unit i picks, or <see cref="NONE"/> when the other team has no units.
        /// </summary>
        public static int[] Of(TeamSetup teamA, TeamSetup teamB)
        {
            var state = new BattleState(0, teamA, teamB, CounterTable.NONE);
            var targets = new int[state.Units.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                BattleUnit target = Targeting.EnsureTarget(state, state.Units[i]);
                targets[i] = target == null ? NONE : target.Id;
            }

            return targets;
        }
    }
}
