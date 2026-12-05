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

        /// <summary>The Recruit dice have no rolls left this prep.</summary>
        NoRollsLeft,

        /// <summary>The unit is below its <see cref="OwnedUnit.PromotionRank"/>, so it cannot pick a branch yet.</summary>
        NotPromotable,

        /// <summary>The unit already picked its branch; a pick is for good.</summary>
        AlreadyPromoted,

        /// <summary>The branch is not one of the 2 a unit can pick.</summary>
        NoSuchBranch,

        /// <summary>The die can't be held: there are no rolls left, it shows no unit, or the throw is a triple.</summary>
        CannotLock,

        /// <summary>Holding the die would hold all 3; one must stay free to be thrown.</summary>
        LastUnlockedDie,

        /// <summary>The unit wears as many pieces as it has gear slots.</summary>
        NoFreeGearSlot,

        /// <summary>There is no such piece (in the Armory or on the unit), or a piece can't move onto the unit already wearing it.</summary>
        InvalidGear,

        /// <summary>The unit can't switch branches: the run has no Retrain boon, or the unit has no branch yet.</summary>
        NotRetrainable,

        /// <summary>This prep's free branch switch (Retrain) is used up; it is free again after the next fight.</summary>
        RetrainUsed,

        /// <summary>A Gear pair or triple can't be claimed while the last one's pick of pieces is still open.</summary>
        GearPickOpen,
    }
}
