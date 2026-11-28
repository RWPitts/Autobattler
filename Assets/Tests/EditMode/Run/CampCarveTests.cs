using System.Linq;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Carving at a Dice run's camp: two faces of the Recruit dice turn into one of the run's classes, and what it refuses.</summary>
    public class CampCarveTests
    {
        private static readonly RunContent Content = RunTestContent.Create(RunTestPlay.QuietEvent());

        private static RunState AtCamp(RunMode mode = RunMode.Dice)
        {
            RunState run = RunState.Start(Content, 1, mode);
            RunTestPlay.GoTo(run, StopType.Camp);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
            return run;
        }

        private static UnitClass NotARunClass(RunState run)
        {
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                var unitClass = (UnitClass)i;
                if (!run.Prep.Classes.Contains(unitClass))
                {
                    return unitClass;
                }
            }

            Assert.Fail("Every class is a run class.");
            return default;
        }

        [TestCase(1, 2)]
        [TestCase(1, 7)]
        [TestCase(17, 4)]
        public void ACarveTurnsTwoFacesIntoTheClassAndLeavesTheCamp(int faceA, int faceB)
        {
            RunState run = AtCamp();
            UnitClass unitClass = run.Prep.Classes[0];
            UnitClass untouched = run.Prep.Dice.FaceClass(3);

            Assert.That(run.CampCarve(unitClass, faceA, faceB), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.FaceClass(faceA), Is.EqualTo(unitClass));
            Assert.That(run.Prep.Dice.FaceClass(faceB), Is.EqualTo(unitClass));
            Assert.That(run.Prep.Dice.FaceClass(3), Is.EqualTo(untouched));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void ACarveNeedsACamp()
        {
            RunState run = RunState.Start(Content, 1, RunMode.Dice);

            Assert.That(run.CampCarve(run.Prep.Classes[0], 1, 2), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void AShopRunCannotCarve()
        {
            RunState run = AtCamp(RunMode.Shop);

            Assert.That(run.CampCarve(run.Prep.Classes[0], 1, 2), Is.EqualTo(RunResult.WrongMode));
            Assert.That(run.CanCarve(run.Prep.Classes[0]), Is.False);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
        }

        [TestCase(1, 1)]
        [TestCase(-1, 2)]
        [TestCase(1, DiceTray.FACE_COUNT)]
        [TestCase(0, 1)]
        public void ACarveRefusesFacesItCannotTake(int faceA, int faceB)
        {
            RunState run = AtCamp();
            UnitClass unitClass = run.Prep.Classes[0];

            Assert.That(run.CampCarve(unitClass, faceA, faceB), Is.EqualTo(RunResult.InvalidChoice));

            Assert.That(run.Prep.Dice.FaceClass(1), Is.EqualTo(run.Prep.Classes[1]));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
        }

        [Test]
        public void ACarveNeedsOneOfTheRunsClasses()
        {
            RunState run = AtCamp();
            UnitClass other = NotARunClass(run);

            Assert.That(run.CampCarve(other, 1, 2), Is.EqualTo(RunResult.InvalidChoice));
            Assert.That(run.CanCarve(other), Is.False);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
        }

        [Test]
        public void AClassCanTakeACarveOnlyWhileTwoFacesAreAnotherClass()
        {
            RunState run = AtCamp();
            UnitClass unitClass = run.Prep.Classes[0];
            Assert.That(run.CanCarve(unitClass), Is.True);

            int face = 0;
            for (int carve = 0; carve < 7; carve++)
            {
                int a = NextOther(run, unitClass, ref face);
                int b = NextOther(run, unitClass, ref face);
                run.Prep.Dice.Carve(unitClass, a, b, run.Prep.Party.Level);
            }

            Assert.That(run.CanCarve(unitClass), Is.False);
            Assert.That(run.CanCarve(run.Prep.Classes[1]), Is.True);
        }

        private static int NextOther(RunState run, UnitClass unitClass, ref int face)
        {
            while (run.Prep.Dice.FaceClass(face) == unitClass)
            {
                face++;
            }

            return face++;
        }
    }
}
