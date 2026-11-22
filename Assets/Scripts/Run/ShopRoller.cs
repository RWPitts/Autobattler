using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Rolls one shop card: a price tier by the party level's odds, then a unit uniformly from that tier's available
    /// units (the catalog units of the run's classes). A tier with no units hands its odds to the next cheaper tier
    /// that has units, or to the next pricier one when no cheaper tier has any.
    /// </summary>
    internal sealed class ShopRoller
    {
        private readonly List<CatalogEntry>[] unitsByTier = new List<CatalogEntry>[RunRules.PRICE_TIERS];
        private readonly int[,] oddsPercent = new int[RunRules.MAX_PARTY_LEVEL, RunRules.PRICE_TIERS];

        public ShopRoller(UnitCatalog catalog, IEnumerable<UnitClass> classes)
        {
            var rotation = new HashSet<UnitClass>(classes);
            for (int tier = 0; tier < unitsByTier.Length; tier++)
            {
                unitsByTier[tier] = new List<CatalogEntry>();
            }

            foreach (CatalogEntry entry in catalog.Entries)
            {
                if (rotation.Contains(entry.Class))
                {
                    unitsByTier[entry.Price - 1].Add(entry);
                }
            }

            for (int level = 1; level <= RunRules.MAX_PARTY_LEVEL; level++)
            {
                for (int tier = 0; tier < unitsByTier.Length; tier++)
                {
                    int target = NearestStockedTier(tier);
                    if (target >= 0)
                    {
                        oddsPercent[level - 1, target] += RunRules.ShopOddsPercent(level, tier + 1);
                    }
                }
            }
        }

        /// <summary>One card, or null when the run's classes have no units at all.</summary>
        public CatalogEntry Roll(int partyLevel, SeededRandom random)
        {
            int roll = random.NextInt(RunRules.PERCENT);
            for (int tier = 0; tier < unitsByTier.Length; tier++)
            {
                roll -= oddsPercent[partyLevel - 1, tier];
                if (roll < 0)
                {
                    List<CatalogEntry> units = unitsByTier[tier];
                    return units[random.NextInt(units.Count)];
                }
            }

            return null;
        }

        private int NearestStockedTier(int tier)
        {
            for (int cheaper = tier; cheaper >= 0; cheaper--)
            {
                if (unitsByTier[cheaper].Count > 0)
                {
                    return cheaper;
                }
            }

            for (int pricier = tier + 1; pricier < unitsByTier.Length; pricier++)
            {
                if (unitsByTier[pricier].Count > 0)
                {
                    return pricier;
                }
            }

            return -1;
        }
    }
}
