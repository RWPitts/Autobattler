using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>The real unit catalog's Act pools: how many units each Act has, which origins stay whole, and what the dice draw.</summary>
    public class ActPoolTests
    {
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const int ORIGIN_PAIR_ACT = 1;
        private const int MIN_WHOLE_PAIRS = 2;

        private UnitCatalogAsset asset;
        private UnitCatalog catalog;

        [SetUp]
        public void LoadCatalog()
        {
            asset = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            Assert.IsNotNull(asset, "Missing " + CATALOG_PATH);
            catalog = asset.BuildCatalog();
        }

        private List<CatalogEntry> PoolOf(int act)
        {
            return catalog.Entries.Where(entry => entry.IsInPool(act)).ToList();
        }

        [TestCase(1, 8, 1)]
        [TestCase(2, 8, 1)]
        [TestCase(3, 8, 1)]
        [TestCase(4, 16, 2)]
        [TestCase(6, 16, 2)]
        [TestCase(7, 24, 3)]
        [TestCase(RunRules.ACT_COUNT, 24, 3)]
        public void AnActsPoolHoldsEightMoreUnitsAtEachWaveAndOnePerClassPerWave(int act, int units, int perClass)
        {
            List<CatalogEntry> pool = PoolOf(act);

            Assert.That(pool.Count, Is.EqualTo(units));
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                Assert.That(pool.Count(entry => entry.Class == (UnitClass)i), Is.EqualTo(perClass), "class " + (UnitClass)i);
            }
        }

        [Test]
        public void EveryUnitIsInThePoolOfItsFirstActAndOfEveryLaterOne()
        {
            foreach (CatalogEntry entry in catalog.Entries)
            {
                Assert.That(entry.IsInPool(entry.FirstAct), Is.True, entry.Id);
                Assert.That(entry.IsInPool(RunRules.ACT_COUNT), Is.True, entry.Id);
                Assert.That(entry.IsInPool(entry.FirstAct - 1), Is.False, entry.Id);
            }
        }

        [Test]
        public void EveryOneOfTheTwentyEightSixClassRotationsKeepsTwoOfActOnesFourOriginPairsWhole()
        {
            List<UnitClass> all = Enumerable.Range(0, RunRules.CLASS_COUNT).Select(i => (UnitClass)i).ToList();
            Dictionary<UnitOrigin, List<UnitClass>> pairs = asset.Units
                .Where(unit => unit.FirstAct <= ORIGIN_PAIR_ACT)
                .GroupBy(unit => unit.Origin)
                .ToDictionary(group => group.Key, group => group.Select(unit => unit.UnitClass).ToList());
            Assert.That(pairs.Count, Is.EqualTo(4), "Act 1 has four origins");
            Assert.That(pairs.Values.All(classes => classes.Count == 2), Is.True, "each of them a pair");

            int rotations = 0;
            for (int first = 0; first < all.Count; first++)
            {
                for (int second = first + 1; second < all.Count; second++)
                {
                    rotations++;
                    var kept = all.Where(c => c != all[first] && c != all[second]).ToList();
                    int whole = pairs.Values.Count(classes => classes.All(kept.Contains));

                    Assert.That(whole, Is.GreaterThanOrEqualTo(MIN_WHOLE_PAIRS), "without " + all[first] + " and " + all[second]);
                }
            }

            Assert.That(rotations, Is.EqualTo(28));
        }

        [Test]
        public void TheDiceOfANewRunShowOnlyUnitsOfTheActsPoolAndOfTheRunsClasses()
        {
            var seen = new HashSet<string>();
            for (int seed = 1; seed <= 150; seed++)
            {
                var prep = new PrepState(catalog, seed, 1000);
                for (int roll = 0; roll < 6; roll++)
                {
                    for (int die = 0; die < RunRules.DICE_COUNT; die++)
                    {
                        CatalogEntry card = prep.Dice.CardAt(die);
                        if (card == null)
                        {
                            continue;
                        }

                        Assert.That(card.IsInPool(prep.Act), Is.True, card.Id + " in seed " + seed);
                        Assert.That(prep.Classes, Does.Contain(card.Class));
                        seen.Add(card.Id);
                    }

                    prep.Rethrow();
                }
            }

            Assert.That(seen, Is.Not.Empty);
            Assert.That(seen.All(id => PoolOf(1).Any(entry => entry.Id == id)), Is.True);
        }
    }
}
