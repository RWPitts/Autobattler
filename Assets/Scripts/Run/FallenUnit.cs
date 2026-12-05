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
        /// <param name="cost">The hearts the unit is worth (<see cref="RunBonuses.HeartCost"/>).</param>
        internal FallenUnit(Slot slot, OwnedUnit unit, int cost, FallenChoice choice = FallenChoice.Undecided)
        {
            Slot = slot;
            Unit = unit;
            Cost = cost;
            Choice = choice;
        }

        /// <summary>The board slot the unit fell from; it returns to it when it is brought back.</summary>
        public Slot Slot { get; }

        public OwnedUnit Unit { get; }

        public FallenChoice Choice { get; internal set; }

        /// <summary>The hearts it costs to bring the unit back: its worth by rank (<see cref="RunBonuses.HeartCost"/>).</summary>
        public int Cost { get; }
    }
}
