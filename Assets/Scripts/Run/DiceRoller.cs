using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Throws one Recruit die: a face uniformly, a price tier by the party level's shop odds, then a unit uniformly from
    /// the catalog units of the face's class at that tier. A tier the class has no units in falls back to the nearest
    /// stocked tier of that class, cheaper first.
    /// </summary>
    internal sealed class DiceRoller
    {
        private readonly Dictionary<UnitClass, List<CatalogEntry>[]> unitsByClass = new Dictionary<UnitClass, List<CatalogEntry>[]>();

        public DiceRoller(UnitCatalog catalog, IEnumerable<UnitClass> classes)
        {
            foreach (UnitClass unitClass in classes)
            {
                var tiers = new List<CatalogEntry>[RunRules.PRICE_TIERS];
                for (int tier = 0; tier < tiers.Length; tier++)
                {
                    tiers[tier] = new List<CatalogEntry>();
                }

                unitsByClass[unitClass] = tiers;
            }

            foreach (CatalogEntry entry in catalog.Entries)
            {
                if (unitsByClass.TryGetValue(entry.Class, out List<CatalogEntry>[] tiers))
                {
                    tiers[entry.Price - 1].Add(entry);
                }
            }
        }

        /// <summary>The face (0 to 5) the die lands on and the unit it gives; the unit is null when the face's class has no units.</summary>
        public (int Face, CatalogEntry Unit) Throw(RecruitDie die, int partyLevel, SeededRandom random)
        {
            int face = random.NextInt(RunRules.DIE_FACES);
            return (face, Roll(die.FaceAt(face), partyLevel, random));
        }

        private CatalogEntry Roll(UnitClass unitClass, int partyLevel, SeededRandom random)
        {
            int roll = random.NextInt(RunRules.PERCENT);
            int tier = 0;
            while (tier < RunRules.PRICE_TIERS - 1 && roll >= RunRules.ShopOddsPercent(partyLevel, tier + 1))
            {
                roll -= RunRules.ShopOddsPercent(partyLevel, tier + 1);
                tier++;
            }

            if (!unitsByClass.TryGetValue(unitClass, out List<CatalogEntry>[] tiers))
            {
                return null;
            }

            List<CatalogEntry> units = NearestStockedTier(tiers, tier);
            return units == null ? null : units[random.NextInt(units.Count)];
        }

        private static List<CatalogEntry> NearestStockedTier(List<CatalogEntry>[] tiers, int tier)
        {
            for (int cheaper = tier; cheaper >= 0; cheaper--)
            {
                if (tiers[cheaper].Count > 0)
                {
                    return tiers[cheaper];
                }
            }

            for (int pricier = tier + 1; pricier < tiers.Length; pricier++)
            {
                if (tiers[pricier].Count > 0)
                {
                    return tiers[pricier];
                }
            }

            return null;
        }
    }
}
