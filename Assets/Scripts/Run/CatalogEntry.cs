using System;

namespace Autobattler.Run
{
    /// <summary>One kind of unit the shop can sell: its catalog id, price (1 to 3 gold) and class.</summary>
    public sealed class CatalogEntry
    {
        public CatalogEntry(string id, int price, UnitClass unitClass)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A catalog entry needs an id.", nameof(id));
            }

            if (price < 1 || price > RunRules.PRICE_TIERS)
            {
                throw new ArgumentOutOfRangeException(nameof(price));
            }

            Id = id;
            Price = price;
            Class = unitClass;
        }

        public string Id { get; }
        public int Price { get; }
        public UnitClass Class { get; }
    }
}
