namespace Autobattler.Run
{
    /// <summary>
    /// A unit the player owns (on the bench or the board): one individual with its own rank and XP. Fighting and
    /// training change them; the roster holds the unit in a slot and moves it between slots.
    /// </summary>
    public sealed class OwnedUnit
    {
        internal OwnedUnit(CatalogEntry entry, int rank, int xp = 0)
        {
            Entry = entry;
            Rank = rank;
            Xp = xp;
        }

        public CatalogEntry Entry { get; }
        public int Rank { get; private set; }

        /// <summary>The XP toward the next rank (always 0 at the maximum rank).</summary>
        public int Xp { get; private set; }

        /// <summary>The XP this unit needs to reach the next rank; 0 at the maximum rank.</summary>
        public int XpToNext => UnitXp.ToNextRank(Rank);

        /// <summary>All the XP the unit stands for, which a copy hands over when it trains another unit.</summary>
        public int TotalXp => UnitXp.Total(Rank, Xp);

        /// <summary>What selling the unit returns.</summary>
        public int SellPrice => UnitXp.SellPrice(Entry.Price, Rank);

        /// <summary>Gives XP, ranking the unit up as often as it earns; returns how many ranks it gained.</summary>
        internal int AddXp(int amount)
        {
            int before = Rank;
            (Rank, Xp) = UnitXp.Advance(Rank, Xp, amount);
            return Rank - before;
        }
    }
}
