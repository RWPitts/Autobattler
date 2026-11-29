using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class ClassRotationTests
    {
        [Test]
        public void EverySeedPicksSixDistinctClassesInClassOrder()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                UnitClass[] picked = ClassRotation.Pick(new SeededRandom(seed));

                Assert.That(picked.Length, Is.EqualTo(RunRules.ROTATION_CLASS_COUNT), "seed " + seed);
                Assert.That(new HashSet<UnitClass>(picked).Count, Is.EqualTo(RunRules.ROTATION_CLASS_COUNT), "seed " + seed);
                Assert.That(picked, Is.Ordered, "seed " + seed);
            }
        }

        [Test]
        public void TheSameSeedPicksTheSameClasses()
        {
            Assert.That(ClassRotation.Pick(new SeededRandom(77)), Is.EqualTo(ClassRotation.Pick(new SeededRandom(77))));
        }

        [Test]
        public void SeedsVaryTheRotationAndEveryClassCanBeLeftOut()
        {
            var timesPicked = new int[RunRules.CLASS_COUNT];
            for (int seed = 0; seed < 100; seed++)
            {
                foreach (UnitClass unitClass in ClassRotation.Pick(new SeededRandom(seed)))
                {
                    timesPicked[(int)unitClass]++;
                }
            }

            foreach (int times in timesPicked)
            {
                Assert.That(times, Is.GreaterThan(0).And.LessThan(100));
            }
        }

        [Test]
        public void ARunsDiceOnlyShowItsSixClasses()
        {
            PrepState prep = RunTestSupport.NewPrep(seed: 5);
            var rotation = new HashSet<UnitClass>(prep.Classes);
            var seen = new HashSet<UnitClass>();

            for (int rethrow = 0; rethrow < 300; rethrow++)
            {
                prep.Dice.Throw(prep.Party.Level);
                for (int die = 0; die < RunRules.DICE_COUNT; die++)
                {
                    UnitClass unitClass = prep.Dice.CardAt(die).Class;
                    Assert.That(rotation, Does.Contain(unitClass));
                    seen.Add(unitClass);
                }
            }

            Assert.That(prep.Classes.Count, Is.EqualTo(RunRules.ROTATION_CLASS_COUNT));
            Assert.That(seen, Is.EquivalentTo(rotation));
        }
    }
}
