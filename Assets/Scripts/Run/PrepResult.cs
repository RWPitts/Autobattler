namespace Autobattler.Run
{
    /// <summary>What an action did: <see cref="Ok"/>, or the reason it was refused (nothing changes then).</summary>
    public enum PrepResult
    {
        Ok,
        NotEnoughGold,
        BenchFull,
        BoardFull,
        InvalidCell,
        InvalidBenchSlot,
        InvalidCard,
        EmptyCard,
        EmptySlot,
        MaxLevel,
        NotSameUnit,
        MaxRank,

        /// <summary>The action belongs to the other run mode (a shop action in a Dice run, or a dice action in a Shop run).</summary>
        WrongMode,

        /// <summary>The Recruit dice have no rolls left this prep.</summary>
        NoRollsLeft,
    }
}
