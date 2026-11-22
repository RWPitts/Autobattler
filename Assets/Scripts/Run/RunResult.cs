namespace Autobattler.Run
{
    /// <summary>What a run action did: <see cref="Ok"/>, or the reason it was refused (nothing changes then).</summary>
    public enum RunResult
    {
        Ok,

        /// <summary>The action does not belong to what the player is doing now (or the run is over).</summary>
        WrongPhase,

        /// <summary>The stop is not one the player can move to from here.</summary>
        NotLinked,

        /// <summary>No such offer or event choice.</summary>
        InvalidIndex,

        /// <summary>The merchant's unit was already bought.</summary>
        AlreadyTaken,

        NotEnoughGold,
        BenchFull,

        /// <summary>The choice would take the last life.</summary>
        WouldEndRun,
    }
}
