using System;

namespace Autobattler.Run
{
    /// <summary>
    /// A unit the player owns (on the bench or the board): one individual with its own rank and XP. Fighting and
    /// training change them; the roster holds the unit in a slot and moves it between slots.
    /// </summary>
    public sealed class OwnedUnit
    {
        private int? sellPriceLimit;

        /// <param name="sellPriceLimit">The most the unit ever sells for, or null for no limit. A claimed die face passes 0.</param>
        internal OwnedUnit(CatalogEntry entry, int rank, int xp = 0, bool isWounded = false, int? sellPriceLimit = null)
        {
            Entry = entry;
            Rank = rank;
            Xp = xp;
            IsWounded = isWounded;
            this.sellPriceLimit = sellPriceLimit;
        }

        public CatalogEntry Entry { get; }
        public int Rank { get; private set; }

        /// <summary>The XP toward the next rank (always 0 at the maximum rank).</summary>
        public int Xp { get; private set; }

        /// <summary>The XP this unit needs to reach the next rank; 0 at the maximum rank.</summary>
        public int XpToNext => UnitXp.ToNextRank(Rank);

        /// <summary>All the XP the unit stands for, which a copy hands over when it trains another unit.</summary>
        public int TotalXp => UnitXp.Total(Rank, Xp);

        /// <summary>A Wounded unit starts its next fight at half HP. It stays Wounded (also on the bench) until it has fought once or is healed.</summary>
        public bool IsWounded { get; private set; }

        /// <summary>What selling the unit returns.</summary>
        public int SellPrice => sellPriceLimit.HasValue
            ? Math.Min(UnitXp.SellPrice(Entry.Price, Rank), sellPriceLimit.Value)
            : UnitXp.SellPrice(Entry.Price, Rank);

        internal int SellPriceLimitForSave => sellPriceLimit ?? 0;

        internal bool HasSellPriceLimit => sellPriceLimit.HasValue;

        internal void MergeSellPriceLimit(OwnedUnit copy)
        {
            if (sellPriceLimit.HasValue || copy.sellPriceLimit.HasValue)
            {
                int targetValue = sellPriceLimit ?? Entry.Price;
                int copyValue = copy.sellPriceLimit ?? copy.Entry.Price;
                sellPriceLimit = Math.Max(SellPrice, targetValue + copyValue);
            }
        }

        internal void Wound()
        {
            IsWounded = true;
        }

        internal void Heal()
        {
            IsWounded = false;
        }

        /// <summary>Gives XP, ranking the unit up as often as it earns; returns how many ranks it gained.</summary>
        internal int AddXp(int amount)
        {
            int before = Rank;
            (Rank, Xp) = UnitXp.Advance(Rank, Xp, amount);
            return Rank - before;
        }
    }
}
