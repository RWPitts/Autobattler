using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Draws the units that rewards hand out, always from the run's classes: an elite's 3 free recruits (one of
    /// them from the highest price tier the classes have), the merchant's 3 ranked units, and an event's random unit.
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

        /// <summary>3 free recruits, one of the highest price tier, in a random order. Empty when the classes have no units.</summary>
        public UnitOffer[] EliteOffers(SeededRandom random, int recruitRank)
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
            return ToOffers(picks, recruitRank, entry => 0);
        }

        /// <summary>3 units at the greater of rank 3 and the catch-up rank, each priced by <see cref="RunRules.MerchantPrice"/> for the run's mode. Empty when the classes have no units.</summary>
        public UnitOffer[] MerchantOffers(SeededRandom random, int recruitRank, RunMode mode = RunMode.Shop)
        {
            if (units.Count == 0)
            {
                return Array.Empty<UnitOffer>();
            }

            List<CatalogEntry> picks = Draw(new List<CatalogEntry>(units), RunRules.OFFER_SIZE, random);
            return ToOffers(picks, Math.Max(RunRules.MERCHANT_RANK, recruitRank), entry => RunRules.MerchantPrice(entry.Price, mode));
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

        private static UnitOffer[] ToOffers(List<CatalogEntry> picks, int rank, Func<CatalogEntry, int> priceOf)
        {
            var offers = new UnitOffer[picks.Count];
            for (int i = 0; i < offers.Length; i++)
            {
                offers[i] = new UnitOffer(picks[i], rank, priceOf(picks[i]));
            }

            return offers;
        }
    }
}
