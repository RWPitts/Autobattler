using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Draws the units that rewards hand out, always from the run's classes: an elite's 3 free 1-star units (one of
    /// them from the highest price tier the classes have), the merchant's 3 units at 2 stars, and an event's random unit.
    /// The 3 units of an offer differ whenever the classes have enough units.
    /// </summary>
    internal sealed class OfferRoller
    {
        private readonly List<CatalogEntry> units = new List<CatalogEntry>();
        private readonly int topPrice;

        public OfferRoller(UnitCatalog catalog, IEnumerable<UnitClass> classes)
        {
            var rotation = new HashSet<UnitClass>(classes);
            foreach (CatalogEntry entry in catalog.Entries)
            {
                if (rotation.Contains(entry.Class))
                {
                    units.Add(entry);
                    topPrice = Math.Max(topPrice, entry.Price);
                }
            }
        }

        /// <summary>3 free 1-star units, one of the highest price tier, in a random order. Empty when the classes have no units.</summary>
        public UnitOffer[] EliteOffers(SeededRandom random)
        {
            if (units.Count == 0)
            {
                return Array.Empty<UnitOffer>();
            }

            var top = new List<CatalogEntry>();
            foreach (CatalogEntry entry in units)
            {
                if (entry.Price == topPrice)
                {
                    top.Add(entry);
                }
            }

            CatalogEntry guaranteed = top[random.NextInt(top.Count)];
            var others = new List<CatalogEntry>(units);
            others.Remove(guaranteed);
            List<CatalogEntry> picks = Draw(others, RunRules.OFFER_SIZE - 1, random);
            picks.Insert(random.NextInt(RunRules.OFFER_SIZE), guaranteed);
            return ToOffers(picks, 1, entry => 0);
        }

        /// <summary>3 units at 2 stars, each priced at 3 times its catalog price. Empty when the classes have no units.</summary>
        public UnitOffer[] MerchantOffers(SeededRandom random)
        {
            if (units.Count == 0)
            {
                return Array.Empty<UnitOffer>();
            }

            List<CatalogEntry> picks = Draw(new List<CatalogEntry>(units), RunRules.OFFER_SIZE, random);
            return ToOffers(picks, RunRules.MERCHANT_STAR, entry => RunRules.MerchantPrice(entry.Price));
        }

        /// <summary>One unit of the run's classes at any price, or null when there are none.</summary>
        public CatalogEntry RandomUnit(SeededRandom random)
        {
            return units.Count == 0 ? null : units[random.NextInt(units.Count)];
        }

        /// <summary>Takes units out of the pool at random; when the pool runs dry it is refilled with every unit of the classes.</summary>
        private List<CatalogEntry> Draw(List<CatalogEntry> pool, int count, SeededRandom random)
        {
            var picks = new List<CatalogEntry>();
            for (int i = 0; i < count; i++)
            {
                if (pool.Count == 0)
                {
                    pool.AddRange(units);
                }

                int pick = random.NextInt(pool.Count);
                picks.Add(pool[pick]);
                pool.RemoveAt(pick);
            }

            return picks;
        }

        private static UnitOffer[] ToOffers(List<CatalogEntry> picks, int starLevel, Func<CatalogEntry, int> priceOf)
        {
            var offers = new UnitOffer[picks.Count];
            for (int i = 0; i < offers.Length; i++)
            {
                offers[i] = new UnitOffer(picks[i], starLevel, priceOf(picks[i]));
            }

            return offers;
        }
    }
}
