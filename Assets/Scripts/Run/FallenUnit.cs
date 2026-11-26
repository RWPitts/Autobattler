namespace Autobattler.Run
{
    /// <summary>What the player has decided for a unit that fell in a loss.</summary>
    public enum FallenChoice
    {
        /// <summary>Not decided yet: the Fallen step can't be confirmed while any unit is.</summary>
        Undecided,

        /// <summary>The player pays hearts for it; it returns healthy after the first loss and Wounded after later losses.</summary>
        BringBack,

        /// <summary>The player lets it go; it is gone for good when the step is confirmed.</summary>
        LetGo,
    }

    /// <summary>
    /// A unit that died in a loss, waiting on the Fallen step: the board slot it fell from, the unit as it was (its rank
    /// and XP are kept) and what the player has decided so far.
    /// </summary>
    public sealed class FallenUnit
    {
        internal FallenUnit(Slot slot, OwnedUnit unit, FallenChoice choice = FallenChoice.Undecided)
        {
            Slot = slot;
            Unit = unit;
            Choice = choice;
        }

        /// <summary>The board slot the unit fell from; it returns to it when it is brought back.</summary>
        public Slot Slot { get; }

        public OwnedUnit Unit { get; }

        public FallenChoice Choice { get; internal set; }

        /// <summary>The hearts it costs to bring the unit back: 1 for ranks 1 to 3, 2 for ranks 4 to 6, 3 for ranks 7 to 9.</summary>
        public int Cost => RunRules.BringBackCost(Unit.Rank);
    }
}
