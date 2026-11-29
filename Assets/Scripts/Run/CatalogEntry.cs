using System;

namespace Autobattler.Run
{
    /// <summary>One kind of unit the dice can show: its catalog id, tier (1 to 3) and class.</summary>
    public sealed class CatalogEntry
    {
        public CatalogEntry(string id, int tier, UnitClass unitClass)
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
        }

        public string Id { get; }
        public int Tier { get; }
        public UnitClass Class { get; }
    }
}
