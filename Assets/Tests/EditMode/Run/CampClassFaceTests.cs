using System.Linq;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>A camp's class face: a Class face of one of the run's classes goes to the spare faces, and what it refuses.</summary>
    public class CampClassFaceTests
    {
        private static readonly RunContent Content = RunTestContent.Create(RunTestPlay.QuietEvent());

        private static RunState AtCamp()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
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

        [TestCase(0)]
        [TestCase(5)]
        public void AClassFaceGoesToTheSparesAndLeavesTheCamp(int rotationIndex)
        {
            RunState run = AtCamp();
            UnitClass unitClass = run.Prep.Classes[rotationIndex];
            var trayBefore = Enumerable.Range(0, DiceTray.FACE_COUNT).Select(run.Prep.Dice.FaceOf).ToList();

            Assert.That(run.CampClassFace(unitClass), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(unitClass) }));
            Assert.That(Enumerable.Range(0, DiceTray.FACE_COUNT).Select(run.Prep.Dice.FaceOf), Is.EqualTo(trayBefore), "the dice stay as they were");
            Assert.That(run.CampChoicesMade, Is.Empty, "the camp is left");
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void AClassFaceNeedsACamp()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);

            Assert.That(run.CampClassFace(run.Prep.Classes[0]), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.Prep.Dice.SpareFaces, Is.Empty);
        }

        [Test]
        public void AClassFaceNeedsOneOfTheRunsClasses()
        {
            RunState run = AtCamp();

            Assert.That(run.CampClassFace(NotARunClass(run)), Is.EqualTo(RunResult.InvalidChoice));
            Assert.That(run.Prep.Dice.SpareFaces, Is.Empty);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
        }

        [Test]
        public void AClassFaceIsSaved()
        {
            RunState run = AtCamp();
            Assert.That(run.CampClassFace(run.Prep.Classes[2]), Is.EqualTo(RunResult.Ok));

            RunState loaded = RunTestPlay.LoadFromJson(Content, RunTestPlay.Json(run));

            Assert.That(loaded.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(run.Prep.Classes[2]) }));
        }
    }
}
