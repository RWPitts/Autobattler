namespace Autobattler.Run
{
    /// <summary>A unit a reward or the merchant offers: the unit, its star level and the gold it costs (0 for an elite reward).</summary>
    public sealed class UnitOffer
    {
        internal UnitOffer(CatalogEntry entry, int starLevel, int price)
        {
            Entry = entry;
            StarLevel = starLevel;
            Price = price;
        }

        public CatalogEntry Entry { get; }
        public int StarLevel { get; }
        public int Price { get; }
    }
}
