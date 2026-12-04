namespace Autobattler.Run
{
    /// <summary>A piece of gear an elite reward or the merchant offers, and the gold it costs (0 for an elite reward).</summary>
    public sealed class GearOffer
    {
        internal GearOffer(GearCatalogEntry entry, int price)
        {
            Entry = entry;
            Price = price;
        }

        public GearCatalogEntry Entry { get; }

        /// <summary>The piece as the player gets it.</summary>
        public OwnedGear Piece => Entry.Owned;

        public int Price { get; }
    }
}
