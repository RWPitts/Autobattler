namespace Autobattler.Run
{
    /// <summary>What the player is doing right now: the screen to show.</summary>
    public enum RunPhase
    {
        /// <summary>On the map, picking the next stop.</summary>
        ChooseStop,

        /// <summary>At a fight, elite or boss stop, preparing for the fight (see <see cref="RunState.ResolveFight"/>).</summary>
        Prep,

        /// <summary>After an elite win: picking one of the offered units, or skipping.</summary>
        EliteReward,

        Merchant,
        Event,
        Camp,

        /// <summary>The run has ended; see <see cref="RunState.Status"/>.</summary>
        Over,

        /// <summary>
        /// After a fight whose fallen units cost more hearts than are left: the player brings each one back for hearts or
        /// lets it go, then confirms. It sits at the stop of the fight; see <see cref="RunState.Fallen"/>.
        /// </summary>
        Fallen,

        /// <summary>At a blacksmith stop: combining and sacrificing gear (see <see cref="RunState.Combine"/>), until the player leaves.</summary>
        Blacksmith,

        /// <summary>
        /// At the start of a run: picking 1 of 3 leaders (<see cref="RunState.ChooseLeader"/>). The Captain's unit and the
        /// Banner-Bearer's carve are chosen in this phase too, after the leader.
        /// </summary>
        LeaderPick,

        /// <summary>On the map, before choosing the next stop: picking 1 of 3 boons (<see cref="RunState.ChooseBoon"/>), with one free reroll.</summary>
        BoonPick,
    }
}
