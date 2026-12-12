using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    internal static class RunTestSupport
    {
        /// <summary>Enough gold that a test can rethrow as often as it likes.</summary>
        public const int RICH = 100000;

        /// <summary>One unit per class, all joining the pool in the same Act, named after the class (so every face the dice show is that unit).</summary>
        public static UnitCatalog UniformCatalog(int firstAct = 1)
        {
            var entries = new List<CatalogEntry>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                var unitClass = (UnitClass)i;
                entries.Add(new CatalogEntry(unitClass.ToString(), firstAct, unitClass));
            }

            return new UnitCatalog(entries);
        }

        /// <summary>Every class has a unit for Acts 1, 2 and 3 (ids such as Paladin1, Paladin2, Paladin3: the number is the first Act).</summary>
        public static UnitCatalog WaveCatalog()
        {
            return RunTestContent.WaveUnits();
        }

        public static PrepState NewPrep(int firstAct = 1, int seed = 1, int gold = RICH)
        {
            return new PrepState(UniformCatalog(firstAct), seed, gold);
        }

        /// <summary>The id of the unit of the run's n-th class (0 to 5) in a uniform catalog.</summary>
        public static string UnitId(PrepState prep, int rotationIndex)
        {
            return prep.Classes[rotationIndex].ToString();
        }

        /// <summary>Throws the dice again (free, using no roll) until a die shows a unit with this id, and returns that unit.</summary>
        public static CatalogEntry FindFace(PrepState prep, string id)
        {
            for (int attempt = 0; attempt < 1000; attempt++)
            {
                for (int die = 0; die < RunRules.DICE_COUNT; die++)
                {
                    if (prep.Dice.CardAt(die)?.Id == id)
                    {
                        return prep.Dice.CardAt(die);
                    }
                }

                prep.Dice.Throw(prep.Act);
            }

            Assert.Fail("The dice never showed " + id);
            return null;
        }

        /// <summary>Takes in a unit with this id for free at the party level's recruit rank, as a claim does but without using a roll, and returns the result.</summary>
        public static PrepResult RecruitUnit(PrepState prep, string id)
        {
            return prep.AcquireUnit(FindFace(prep, id), RunRules.ActStartingLevel(prep.Act), 0);
        }

        public static void RecruitUnits(PrepState prep, string id, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Assert.That(RecruitUnit(prep, id), Is.EqualTo(PrepResult.Ok));
            }
        }

        /// <summary>Fills all 8 bench slots without a merge: the run's classes 0 and 1 twice, classes 2 to 5 once.</summary>
        public static void FillBench(PrepState prep)
        {
            int[] rotationIndexes = { 0, 1, 2, 3, 4, 5, 0, 1 };
            foreach (int index in rotationIndexes)
            {
                Assert.That(RecruitUnit(prep, UnitId(prep, index)), Is.EqualTo(PrepResult.Ok));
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

        /// <summary>The dice as text: the unit id each die shows ("-" for none) and the rolls left.</summary>
        public static string DiceText(PrepState prep)
        {
            var ids = new List<string>();
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                ids.Add(prep.Dice.CardAt(die)?.Id ?? "-");
            }

            return string.Join(",", ids) + " rolls " + prep.Dice.RollsLeft;
        }

        public static void MoveOk(PrepState prep, Slot from, Slot to)
        {
            Assert.That(prep.MoveUnit(from, to), Is.EqualTo(PrepResult.Ok));
        }
    }
}
