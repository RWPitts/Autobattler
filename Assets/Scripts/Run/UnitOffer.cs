namespace Autobattler.Run
{
    /// <summary>A unit a reward or the merchant offers: the unit, its rank and the gold it costs (0 for an elite reward).</summary>
    public sealed class UnitOffer
    {
        internal UnitOffer(CatalogEntry entry, int rank, int price)
        {
            Entry = entry;
            Rank = rank;
            Price = price;
        }

        public CatalogEntry Entry { get; }
        public int Rank { get; }
        public int Price { get; }
    }
}
