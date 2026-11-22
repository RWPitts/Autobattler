using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class ShopRollerTests
    {
        private const int ROLLS = 1000;
        private const int SEED = 11;

        private static readonly UnitClass[] ALL_CLASSES =
        {
            UnitClass.Paladin, UnitClass.Rogue, UnitClass.Druid, UnitClass.Wizard,
            UnitClass.Cleric, UnitClass.Ranger, UnitClass.Warlock, UnitClass.Barbarian,
        };

        // The expected counts below were worked out with an independent port of mulberry32 (checked against
        // SeededRandomTests' reference values), so they test the roller's draw order as well as its odds.
        [TestCase(1, new[] { 1000, 0, 0 })]
        [TestCase(2, new[] { 752, 248, 0 })]
        [TestCase(3, new[] { 562, 336, 102 })]
        [TestCase(4, new[] { 414, 375, 211 })]
        [TestCase(5, new[] { 316, 387, 297 })]
        [TestCase(6, new[] { 274, 381, 345 })]
        public void ShopOddsPerPartyLevelGiveExactSeededCounts(int level, int[] expected)
        {
            var roller = new ShopRoller(Catalog(4, 3, 2), ALL_CLASSES);

            Assert.That(TierCounts(roller, level), Is.EqualTo(expected));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void SeededCountsStayCloseToTheOdds(int level)
        {
            var roller = new ShopRoller(Catalog(4, 3, 2), ALL_CLASSES);

            int[] counts = TierCounts(roller, level);

            for (int tier = 0; tier < RunRules.PRICE_TIERS; tier++)
            {
                int expected = RunRules.ShopOddsPercent(level, tier + 1) * ROLLS / RunRules.PERCENT;
                Assert.That(counts[tier], Is.EqualTo(expected).Within(40), "tier " + (tier + 1));
            }
        }

        [Test]
        public void UnitsOfATierAreChosenUniformly()
        {
            var roller = new ShopRoller(Catalog(4, 0, 0), ALL_CLASSES);
            var random = new SeededRandom(SEED);
            var counts = new Dictionary<string, int>();

            for (int i = 0; i < 4000; i++)
            {
                string id = roller.Roll(1, random).Id;
                counts[id] = counts.TryGetValue(id, out int seen) ? seen + 1 : 1;
            }

            Assert.That(counts.Count, Is.EqualTo(4));
            foreach (int count in counts.Values)
            {
                Assert.That(count, Is.EqualTo(1000).Within(150));
            }
        }

        // An empty tier hands its odds to the next cheaper tier that has units.
        [TestCase(new[] { 4, 0, 2 }, 3, new[] { 898, 0, 102 })]
        [TestCase(new[] { 4, 0, 2 }, 6, new[] { 655, 0, 345 })]
        [TestCase(new[] { 4, 3, 0 }, 6, new[] { 274, 726, 0 })]
        [TestCase(new[] { 4, 0, 0 }, 6, new[] { 1000, 0, 0 })]
        [TestCase(new[] { 0, 0, 2 }, 6, new[] { 0, 0, 1000 })]
        // With no cheaper tier stocked, the odds go to the next pricier one.
        [TestCase(new[] { 0, 3, 2 }, 1, new[] { 0, 1000, 0 })]
        [TestCase(new[] { 0, 0, 2 }, 1, new[] { 0, 0, 1000 })]
        public void AnEmptyTierPassesItsOddsToTheNextStockedTier(int[] unitsPerTier, int level, int[] expected)
        {
            var roller = new ShopRoller(Catalog(unitsPerTier[0], unitsPerTier[1], unitsPerTier[2]), ALL_CLASSES);

            Assert.That(TierCounts(roller, level), Is.EqualTo(expected));
        }

        [Test]
        public void OnlyUnitsOfTheRotationAreAvailable()
        {
            var catalog = new UnitCatalog(new[]
            {
                new CatalogEntry("in", 1, UnitClass.Wizard),
                new CatalogEntry("out", 1, UnitClass.Rogue),
                new CatalogEntry("expensive", 3, UnitClass.Rogue),
            });
            var roller = new ShopRoller(catalog, new[] { UnitClass.Wizard });
            var random = new SeededRandom(SEED);

            for (int i = 0; i < 200; i++)
            {
                Assert.That(roller.Roll(6, random).Id, Is.EqualTo("in"));
            }
        }

        [Test]
        public void NoUnitsAtAllRollsEmptyCards()
        {
            var roller = new ShopRoller(Catalog(0, 0, 0), ALL_CLASSES);

            Assert.That(roller.Roll(1, new SeededRandom(SEED)), Is.Null);
        }

        /// <summary>A catalog with this many units at 1, 2 and 3 gold, spread over the classes.</summary>
        private static UnitCatalog Catalog(int oneGold, int twoGold, int threeGold)
        {
            int[] perTier = { oneGold, twoGold, threeGold };
            var entries = new List<CatalogEntry>();
            for (int tier = 0; tier < perTier.Length; tier++)
            {
                for (int i = 0; i < perTier[tier]; i++)
                {
                    entries.Add(new CatalogEntry("u" + (tier + 1) + "_" + i, tier + 1, ALL_CLASSES[i % ALL_CLASSES.Length]));
                }
            }

            return new UnitCatalog(entries);
        }

        private static int[] TierCounts(ShopRoller roller, int level)
        {
            var random = new SeededRandom(SEED);
            var counts = new int[RunRules.PRICE_TIERS];
            for (int i = 0; i < ROLLS; i++)
            {
                counts[roller.Roll(level, random).Price - 1]++;
            }

            return counts;
        }
    }
}
