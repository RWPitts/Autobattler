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

        /// <summary>The unit is below <see cref="RunRules.PROMOTION_RANK"/>, so it cannot pick a branch yet.</summary>
        NotPromotable,

        /// <summary>The unit already picked its branch; a pick is for good.</summary>
        AlreadyPromoted,

        /// <summary>The branch is not one of the 2 a unit can pick.</summary>
        NoSuchBranch,
    }
}
