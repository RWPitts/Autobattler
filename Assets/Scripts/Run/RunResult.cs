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
        /// <summary>A unit that fell has not been brought back or let go yet, so the Fallen step can't be confirmed.</summary>
        FallenUndecided,
        /// <summary>A unit chosen to be let go could still be brought back with the hearts left, so the Fallen step can't be confirmed.</summary>
        MustBringBack,
        /// <summary>The choice is not one the action allows (a class that is not one of the run's, or a face a die can't take).</summary>
        InvalidChoice,
        /// <summary>There is no piece of gear at that place (in the Armory or on a unit).</summary>
        InvalidGear,
        /// <summary>The blacksmith needs two different pieces, not the same piece twice.</summary>
        SameGear,
        /// <summary>Only normal pieces can be combined: not Masterwork, combined or ability pieces.</summary>
        CannotCombine,
        /// <summary>The boon pick's one free reroll is used up.</summary>
        RerollUsed,

        /// <summary>Gilded Path's classes are still to be picked: pick them before moving on.</summary>
        FacePicksLeft,
    }
}
