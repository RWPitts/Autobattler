using NUnit.Framework;
using static Autobattler.Run.Tests.LeaderBoonTestSupport;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Two die faces swapped on the map's Dice tab: within a die or across dice, the Gold and Gear limit, only on the map, saved.</summary>
    public class FaceSwapTests
    {
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());

        /// <summary>A run on the map before its first move, every face a Class face (face n of each die the n-th run class).</summary>
        private static RunState OnTheMap()
        {
            return FaceTestSupport.WithEveryClassOnEveryDie(StartWithoutLeader(Content, 1), Content);
        }

        [Test]
        public void TwoFacesOfOneDieSwapAndTheDiceAreThrownAgain()
        {
            RunState run = OnTheMap();
            DiceTray dice = run.Prep.Dice;
            DieFace first = dice.FaceOf(0);
            DieFace fourth = dice.FaceOf(3);
            int saves = 0;
            run.OnSavePoint += () => saves++;

            Assert.That(run.SwapFaces(0, 3), Is.EqualTo(RunResult.Ok));

            Assert.That(dice.FaceOf(0), Is.EqualTo(fourth));
            Assert.That(dice.FaceOf(3), Is.EqualTo(first));
            Assert.That(dice.SpareFaces, Is.Empty, "a swap between die faces leaves the spares alone");
            Assert.That(dice.Shows(0) && dice.Shows(1) && dice.Shows(2), Is.True, "the next prep's throw is thrown again with the new faces");
            Assert.That(saves, Is.EqualTo(1));
        }

        [Test]
        public void FacesOfTwoDiceSwap()
        {
            RunState run = OnTheMap();
            DiceTray dice = run.Prep.Dice;
            FaceTestSupport.SetFace(dice, 1, DieFace.Of(FaceKind.Wild), run.Prep.Act);
            DieFace other = dice.FaceOf(14);

            Assert.That(run.SwapFaces(1, 14), Is.EqualTo(RunResult.Ok));

            Assert.That(dice.FaceOf(1), Is.EqualTo(other));
            Assert.That(dice.FaceOf(14), Is.EqualTo(DieFace.Of(FaceKind.Wild)));
        }

        [Test]
        public void ASwapKeepsEachDieToTwoGoldAndGearFaces()
        {
            RunState run = OnTheMap();
            DiceTray dice = run.Prep.Dice;
            int act = run.Prep.Act;
            FaceTestSupport.SetFace(dice, 0, DieFace.Of(FaceKind.Gold), act);
            FaceTestSupport.SetFace(dice, 1, DieFace.Of(FaceKind.Gold), act);
            FaceTestSupport.SetFace(dice, 6, DieFace.Of(FaceKind.Gear), act);
            FaceTestSupport.SetFace(dice, 7, DieFace.Of(FaceKind.Gear), act);
            int classOnSecondDie = 8;

            Assert.That(run.CheckSwapFaces(0, classOnSecondDie), Is.EqualTo(RunResult.InvalidChoice), "the second die holds its 2 Gold and Gear faces");
            Assert.That(run.CheckSwapFaces(classOnSecondDie, 0), Is.EqualTo(RunResult.InvalidChoice), "either way round");
            Assert.That(run.CheckSwapFaces(6, 2), Is.EqualTo(RunResult.InvalidChoice), "the first die is full too");
            Assert.That(run.CheckSwapFaces(0, 6), Is.EqualTo(RunResult.Ok), "Gold for Gear keeps both dice at the limit");
            Assert.That(run.CheckSwapFaces(0, 12), Is.EqualTo(RunResult.Ok), "the third die has room, and the first loses one");
            Assert.That(run.CheckSwapFaces(0, 2), Is.EqualTo(RunResult.Ok), "a swap within one die never changes its count");

            Assert.That(run.SwapFaces(0, 12), Is.EqualTo(RunResult.Ok));
            Assert.That(dice.Dice[0].GoldOrGearCount(), Is.EqualTo(1));
            Assert.That(dice.Dice[2].GoldOrGearCount(), Is.EqualTo(1));
        }

        [Test]
        public void OnlyTwoDifferentTrayFacesSwap()
        {
            RunState run = OnTheMap();

            Assert.That(run.CheckSwapFaces(4, 4), Is.EqualTo(RunResult.InvalidChoice), "a face never swaps with itself");
            Assert.That(run.CheckSwapFaces(-1, 4), Is.EqualTo(RunResult.InvalidChoice));
            Assert.That(run.CheckSwapFaces(4, DiceTray.FACE_COUNT), Is.EqualTo(RunResult.InvalidChoice));
        }

        [Test]
        public void FacesSwapOnlyOnTheMap()
        {
            RunState run = OnTheMap();
            DieFace first = run.Prep.Dice.FaceOf(0);

            GoTo(run, StopType.Fight);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            Assert.That(run.SwapFaces(0, 3), Is.EqualTo(RunResult.WrongPhase), "never during prep");
            Assert.That(run.Prep.Dice.FaceOf(0), Is.EqualTo(first));
        }

        [Test]
        public void SwappedFacesAreSaved()
        {
            RunState run = OnTheMap();
            FaceTestSupport.SetFace(run.Prep.Dice, 2, DieFace.Of(FaceKind.Echo), run.Prep.Act);
            Assert.That(run.SwapFaces(2, 15), Is.EqualTo(RunResult.Ok));

            RunState loaded = LoadFromJson(Content, Json(run));

            Assert.That(loaded.Prep.Dice.FaceOf(15), Is.EqualTo(DieFace.Of(FaceKind.Echo)));
            Assert.That(loaded.Prep.Dice.FaceOf(2), Is.EqualTo(run.Prep.Dice.FaceOf(2)));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }
    }
}
