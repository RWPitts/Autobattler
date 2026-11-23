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
    }
}
