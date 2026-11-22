using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    internal static class RunTestSupport
    {
        /// <summary>Enough gold that a test can reroll as often as it likes.</summary>
        public const int RICH = 100000;

        /// <summary>One unit per class, all at the same price, named after the class (so every card the shop shows has that price).</summary>
        public static UnitCatalog UniformCatalog(int price = 1)
        {
            var entries = new List<CatalogEntry>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                var unitClass = (UnitClass)i;
                entries.Add(new CatalogEntry(unitClass.ToString(), price, unitClass));
            }

            return new UnitCatalog(entries);
        }

        /// <summary>Every class has a 1, a 2 and a 3 gold unit (ids such as Paladin1, Paladin2, Paladin3).</summary>
        public static UnitCatalog TieredCatalog()
        {
            var entries = new List<CatalogEntry>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                var unitClass = (UnitClass)i;
                for (int price = 1; price <= RunRules.PRICE_TIERS; price++)
                {
                    entries.Add(new CatalogEntry(unitClass + price.ToString(), price, unitClass));
                }
            }

            return new UnitCatalog(entries);
        }

        public static PrepState NewPrep(int price = 1, int seed = 1, int gold = RICH)
        {
            return new PrepState(UniformCatalog(price), seed, gold);
        }

        /// <summary>The id of the unit of the run's n-th class (0 to 5) in a uniform catalog.</summary>
        public static string UnitId(PrepState prep, int rotationIndex)
        {
            return prep.Classes[rotationIndex].ToString();
        }

        /// <summary>Rerolls until a card with this id shows, and returns that card's index.</summary>
        public static int FindCard(PrepState prep, string id)
        {
            for (int attempt = 0; attempt < 1000; attempt++)
            {
                for (int card = 0; card < RunRules.SHOP_SIZE; card++)
                {
                    if (prep.Shop.CardAt(card)?.Id == id)
                    {
                        return card;
                    }
                }

                Assert.That(prep.Reroll(), Is.EqualTo(PrepResult.Ok));
            }

            Assert.Fail("The shop never showed " + id);
            return -1;
        }

        /// <summary>Rerolls until a card with this id shows, then tries to buy it and returns that result.</summary>
        public static PrepResult BuyUnit(PrepState prep, string id)
        {
            return prep.BuyCard(FindCard(prep, id));
        }

        public static void BuyUnits(PrepState prep, string id, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Assert.That(BuyUnit(prep, id), Is.EqualTo(PrepResult.Ok));
            }
        }

        /// <summary>Fills all 8 bench slots without a merge: the run's classes 0 and 1 twice, classes 2 to 5 once.</summary>
        public static void FillBench(PrepState prep)
        {
            int[] rotationIndexes = { 0, 1, 2, 3, 4, 5, 0, 1 };
            foreach (int index in rotationIndexes)
            {
                Assert.That(BuyUnit(prep, UnitId(prep, index)), Is.EqualTo(PrepResult.Ok));
            }
        }

        public static Slot Bench(int index)
        {
            return Slot.Bench(index);
        }

        public static Slot Board(int column, int row)
        {
            return Slot.Board(new Cell(column, row));
        }

        public static int BenchCount(PrepState prep)
        {
            int count = 0;
            for (int i = 0; i < RunRules.BENCH_SLOTS; i++)
            {
                if (prep.Roster.Get(Bench(i)) != null)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>The shop as text: the three card ids ("-" for an empty slot) and whether it is frozen.</summary>
        public static string ShopText(PrepState prep)
        {
            var ids = new List<string>();
            for (int card = 0; card < RunRules.SHOP_SIZE; card++)
            {
                ids.Add(prep.Shop.CardAt(card)?.Id ?? "-");
            }

            return string.Join(",", ids) + (prep.Shop.IsFrozen ? " frozen" : "");
        }

        public static void MoveOk(PrepState prep, Slot from, Slot to)
        {
            Assert.That(prep.MoveUnit(from, to), Is.EqualTo(PrepResult.Ok));
        }
    }
}
