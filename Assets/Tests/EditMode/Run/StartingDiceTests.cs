using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>The random weak dice a run starts with, drawn from the run seed.</summary>
    public class StartingDiceTests
    {
        private static readonly FaceKind[] BasicKinds = { FaceKind.Gold, FaceKind.Gear, FaceKind.Training };

        private static List<DieFace> FacesOf(PrepState prep)
        {
            return Enumerable.Range(0, DiceTray.FACE_COUNT).Select(prep.Dice.FaceOf).ToList();
        }

        [Test]
        public void EachDieHasFiveDifferentClassFacesAndOneBasicFaceAndMissesADifferentClass()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                PrepState prep = new PrepState(TieredCatalog(), seed);
                var missing = new HashSet<UnitClass>();
                for (int die = 0; die < RunRules.DICE_COUNT; die++)
                {
                    List<DieFace> faces = FacesOf(prep).GetRange(die * RunRules.DIE_FACES, RunRules.DIE_FACES);
                    List<UnitClass> classes = faces.Where(face => face.Kind == FaceKind.Class).Select(face => face.Class).ToList();

                    Assert.That(classes.Count, Is.EqualTo(RunRules.DIE_FACES - RunRules.DIE_BASIC_FACES), "seed " + seed);
                    Assert.That(classes.Distinct().Count(), Is.EqualTo(classes.Count), "seed " + seed);
                    Assert.That(prep.Classes, Is.SupersetOf(classes), "seed " + seed);
                    Assert.That(faces.Count(face => BasicKinds.Contains(face.Kind)), Is.EqualTo(RunRules.DIE_BASIC_FACES), "seed " + seed);
                    missing.UnionWith(prep.Classes.Except(classes));
                }

                Assert.That(missing.Count, Is.EqualTo(RunRules.DICE_COUNT), "seed " + seed + ": each die misses a different class");
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameDiceAndOtherSeedsUsuallyOthers()
        {
            List<DieFace> first = FacesOf(new PrepState(TieredCatalog(), 7));

            Assert.That(FacesOf(new PrepState(TieredCatalog(), 7)), Is.EqualTo(first));
            int different = Enumerable.Range(8, 20).Count(seed => !FacesOf(new PrepState(TieredCatalog(), seed)).SequenceEqual(first));
            Assert.That(different, Is.GreaterThanOrEqualTo(18));
        }

        [Test]
        public void EveryBasicFaceKindTurnsUp()
        {
            var kinds = new HashSet<FaceKind>();
            for (int seed = 1; seed <= 30; seed++)
            {
                kinds.UnionWith(FacesOf(new PrepState(TieredCatalog(), seed)).Select(face => face.Kind).Where(BasicKinds.Contains));
            }

            Assert.That(kinds, Is.EquivalentTo(BasicKinds));
        }
    }
}
