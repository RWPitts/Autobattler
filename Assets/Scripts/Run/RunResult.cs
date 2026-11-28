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

        /// <summary>The action costs more hearts than the run has.</summary>
        NotEnoughHearts,
        /// <summary>There is no unit in that slot.</summary>
        EmptySlot,
        /// <summary>The unit in that slot is not Wounded, so there is nothing to heal.</summary>
        NotWounded,
        /// <summary>A unit that fell has not been brought back or let go yet, so the Fallen step can't be confirmed.</summary>
        FallenUndecided,
        /// <summary>The action belongs to the other run mode (carving the Recruit dice in a Shop run).</summary>
        WrongMode,
        /// <summary>The choice is not one the action allows (a class or faces a carve can't take).</summary>
        InvalidChoice,
    }
}
