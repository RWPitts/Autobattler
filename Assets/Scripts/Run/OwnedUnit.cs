namespace Autobattler.Run
{
    /// <summary>
    /// A unit the player owns (on the bench or the board). It never changes: a merge replaces the copies with a new
    /// unit one star higher.
    /// </summary>
    public sealed class OwnedUnit
    {
        internal OwnedUnit(CatalogEntry entry, int starLevel, int goldSpent, int acquiredOrder)
        {
            Entry = entry;
            StarLevel = starLevel;
            GoldSpent = goldSpent;
            AcquiredOrder = acquiredOrder;
        }

        public CatalogEntry Entry { get; }
        public int StarLevel { get; }

        /// <summary>All the gold spent on this unit, including every copy merged into it. Selling refunds it.</summary>
        public int GoldSpent { get; }

        /// <summary>
        /// Lower means acquired earlier. A merged unit keeps the lowest number of the copies it was made from, so it
        /// counts as the earliest copy of the next merge.
        /// </summary>
        internal int AcquiredOrder { get; }
    }
}
