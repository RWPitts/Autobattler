namespace Autobattler.Run
{
    /// <summary>What the player has decided for a unit that fell when the hearts could not pay for every fallen unit.</summary>
    public enum FallenChoice
    {
        /// <summary>Not decided yet: the Fallen step can't be confirmed while any unit is.</summary>
        Undecided,

        /// <summary>The player pays hearts for it; it returns healthy to the slot it fell from.</summary>
        BringBack,

        /// <summary>The player lets it go; it is gone for good when the step is confirmed.</summary>
        LetGo,
    }

    /// <summary>
    /// A unit that fell in a fight the hearts could not pay for in full, waiting on the Fallen step: the board slot it fell
    /// from, the unit as it was (its rank and XP are kept) and what the player has decided so far.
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

        /// <summary>The hearts it costs to bring the unit back (<see cref="RunRules.HeartCost"/>).</summary>
        public int Cost => RunRules.HeartCost(Unit.Rank);
    }
}
