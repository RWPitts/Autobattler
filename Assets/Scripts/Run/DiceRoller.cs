using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Rolls for the Recruit dice: a face uniformly, then a tier by the party level's dice odds and a unit uniformly
    /// from the catalog units of the face's class at that tier. A tier the class has no units in falls back to the
    /// nearest stocked tier of that class, cheaper first.
    /// </summary>
    internal sealed class DiceRoller
    {
        private readonly Dictionary<UnitClass, List<CatalogEntry>[]> unitsByClass = new Dictionary<UnitClass, List<CatalogEntry>[]>();
        private readonly List<UnitClass> classes;

        public DiceRoller(UnitCatalog catalog, IEnumerable<UnitClass> classes)
        {
            this.classes = new List<UnitClass>(classes);
            foreach (UnitClass unitClass in this.classes)
            {
                var tiers = new List<CatalogEntry>[RunRules.TIERS];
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
                    tiers[entry.Tier - 1].Add(entry);
                }
            }
        }

        /// <summary>The face (0 to 5) a die lands on.</summary>
        public int RollFace(SeededRandom random)
        {
            return random.NextInt(RunRules.DIE_FACES);
        }

        /// <summary>One of the run's classes, each equally likely (a Wild alone, an Echo with no units owned).</summary>
        public UnitClass RollClass(SeededRandom random)
        {
            return classes[random.NextInt(classes.Count)];
        }

        /// <summary>
        /// A unit of a class at a tier rolled by the party level's dice odds, raised by <paramref name="tierBonus"/> (a
        /// Gilded face) up to the top tier; null when the class has no units.
        /// </summary>
        public CatalogEntry RollUnit(UnitClass unitClass, int partyLevel, SeededRandom random, int tierBonus = 0)
        {
            int roll = random.NextInt(RunRules.PERCENT);
            int tier = 0;
            while (tier < RunRules.TIERS - 1 && roll >= RunRules.DiceOddsPercent(partyLevel, tier + 1))
            {
                roll -= RunRules.DiceOddsPercent(partyLevel, tier + 1);
                tier++;
            }

            return DrawAtTier(unitClass, System.Math.Min(tier + 1 + tierBonus, RunRules.TIERS), random);
        }

        /// <summary>A unit of a class at a tier (1 to 3), or at the nearest stocked tier; null when the class has no units.</summary>
        public CatalogEntry DrawAtTier(UnitClass unitClass, int tier, SeededRandom random)
        {
            if (!unitsByClass.TryGetValue(unitClass, out List<CatalogEntry>[] tiers))
            {
                return null;
            }

            List<CatalogEntry> units = NearestStockedTier(tiers, tier - 1);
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
