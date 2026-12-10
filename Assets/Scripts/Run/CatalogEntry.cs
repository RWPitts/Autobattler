using System;

namespace Autobattler.Run
{
    /// <summary>One kind of unit the dice can show: its catalog id, tier (1 to 3), class, and which promotion options it has data for.</summary>
    public sealed class CatalogEntry
    {
        /// <param name="options">Which promotion options have data; null for <see cref="PromotionOptions.Default"/>.</param>
        public CatalogEntry(string id, int tier, UnitClass unitClass, PromotionOptions options = null)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A catalog entry needs an id.", nameof(id));
            }

            if (tier < 1 || tier > RunRules.TIERS)
            {
                throw new ArgumentOutOfRangeException(nameof(tier));
            }

            Id = id;
            Tier = tier;
            Class = unitClass;
            Options = options ?? PromotionOptions.Default;
        }

        public string Id { get; }
        public int Tier { get; }
        public UnitClass Class { get; }
        public PromotionOptions Options { get; }
    }
}
