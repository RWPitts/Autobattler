using NUnit.Framework;
using static Autobattler.Run.Tests.LeaderBoonTestSupport;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>The spare faces placed on a die (a swap, the Gold and Gear limit, only on the map) and the blacksmith's Gild.</summary>
    public class SpareFaceTests
    {
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());

        private static RunState AtBlacksmith(int gold)
        {
            RunState run = StartWithoutLeader(Content, 1);
            GoTo(run, StopType.Blacksmith);
            run = FaceTestSupport.WithEveryClassOnEveryDie(run, Content);
            run.Prep.SpendGold(run.Prep.Gold);
            run.Prep.AddGold(gold);
            return run;
        }

        /// <summary>A run on the map before its first move, every face a Class face, with these spare faces.</summary>
        private static RunState OnTheMapWithSpares(params DieFace[] spares)
        {
            RunState run = FaceTestSupport.WithEveryClassOnEveryDie(StartWithoutLeader(Content, 1), Content);
            foreach (DieFace spare in spares)
            {
                run.Prep.Dice.AddSpare(spare);
            }

            return run;
        }

        [Test]
        public void GildTakesOnlyPlainClassFaces()
        {
            RunState run = AtBlacksmith(RunRules.GILD_COST * 2);
            int act = run.Prep.Act;
            FaceTestSupport.SetFace(run.Prep.Dice, 0, DieFace.Of(FaceKind.Gold), act);
            FaceTestSupport.SetFace(run.Prep.Dice, 1, DieFace.Of(FaceKind.Wild), act);
            run.Prep.Dice.Gild(2, act);
            FaceTestSupport.SetFace(run.Prep.Dice, 3, DieFace.Of(FaceKind.Echo), act);

            for (int face = 0; face < 4; face++)
            {
                Assert.That(run.CheckGild(face), Is.EqualTo(RunResult.InvalidChoice), "face " + face);
            }

            Assert.That(run.CheckGild(4), Is.EqualTo(RunResult.Ok));
            Assert.That(GildPicker.CheckAny(run), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void GildPutsTheGildedFaceOfItsClassOnTheDieForItsPrice()
        {
            RunState run = AtBlacksmith(RunRules.GILD_COST + 1);
            UnitClass unitClass = run.Prep.Dice.FaceClass(4);

            Assert.That(run.Gild(4), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.FaceOf(4), Is.EqualTo(DieFace.Of(FaceKind.Gilded, unitClass)));
            Assert.That(run.Prep.Dice.SpareFaces, Is.Empty, "the Gild changes a die, it adds no spare face");
            Assert.That(run.Prep.Gold, Is.EqualTo(1));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Blacksmith));
        }

        [Test]
        public void GildSaysWhyNoFaceCanBeGilded()
        {
            RunState broke = AtBlacksmith(RunRules.GILD_COST - 1);
            Assert.That(GildPicker.CheckAny(broke), Is.EqualTo(RunResult.NotEnoughGold));

            RunState noClassFace = AtBlacksmith(RunRules.GILD_COST);
            KeepClassFaces(noClassFace, 0);
            Assert.That(GildPicker.CheckAny(noClassFace), Is.EqualTo(RunResult.InvalidChoice));
        }

        [Test]
        public void APlacedSpareSwapsWithTheFaceItReplacesAndTheDiceAreThrownAgain()
        {
            DieFace wild = DieFace.Of(FaceKind.Wild);
            RunState run = OnTheMapWithSpares(wild);
            DiceTray dice = run.Prep.Dice;
            DieFace replaced = dice.FaceOf(4);
            int saves = 0;
            run.OnSavePoint += () => saves++;

            Assert.That(run.PlaceSpare(0, 4), Is.EqualTo(RunResult.Ok));

            Assert.That(dice.FaceOf(4), Is.EqualTo(wild));
            Assert.That(dice.SpareFaces, Is.EqualTo(new[] { replaced }), "the replaced face is a spare now, nothing is lost");
            Assert.That(dice.Shows(0) && dice.Shows(1) && dice.Shows(2), Is.True, "the next prep's throw is thrown again with the new face");
            Assert.That(saves, Is.EqualTo(1));

            Assert.That(run.PlaceSpare(0, 4), Is.EqualTo(RunResult.Ok), "faces move freely: it can go straight back");
            Assert.That(dice.FaceOf(4), Is.EqualTo(replaced));
            Assert.That(dice.SpareFaces, Is.EqualTo(new[] { wild }));
        }

        [Test]
        public void ASpareKeepsADieToTwoGoldAndGearFaces()
        {
            RunState run = OnTheMapWithSpares();
            DiceTray dice = run.Prep.Dice;
            FaceTestSupport.SetFace(dice, 0, DieFace.Of(FaceKind.Gear), run.Prep.Act);
            FaceTestSupport.SetFace(dice, 1, DieFace.Of(FaceKind.Gear), run.Prep.Act);
            dice.AddSpare(DieFace.Of(FaceKind.Gold));
            int gold = dice.SpareFaces.Count - 1;
            int classFace = 0;

            Assert.That(dice.SpareFaces[classFace].Kind, Is.EqualTo(FaceKind.Class), "the first replaced face");
            Assert.That(run.CheckPlaceSpare(gold, 2), Is.EqualTo(RunResult.InvalidChoice), "the first die holds its 2 Gold and Gear faces");
            Assert.That(run.CheckPlaceSpare(gold, 0), Is.EqualTo(RunResult.Ok), "replacing a Gear face keeps the die at the limit");
            Assert.That(run.CheckPlaceSpare(gold, RunRules.DIE_FACES), Is.EqualTo(RunResult.Ok), "another die has room");
            Assert.That(run.CheckPlaceSpare(classFace, 2), Is.EqualTo(RunResult.Ok), "any other face fits");
        }

        [Test]
        public void SparesArePlacedOnlyOnTheMapAndOnlyOnATrayFace()
        {
            RunState run = OnTheMapWithSpares(DieFace.Of(FaceKind.Echo));

            Assert.That(run.CheckPlaceSpare(1, 0), Is.EqualTo(RunResult.InvalidChoice), "no such spare");
            Assert.That(run.CheckPlaceSpare(0, -1), Is.EqualTo(RunResult.InvalidChoice));
            Assert.That(run.CheckPlaceSpare(0, DiceTray.FACE_COUNT), Is.EqualTo(RunResult.InvalidChoice));

            GoTo(run, StopType.Fight);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            Assert.That(run.PlaceSpare(0, 0), Is.EqualTo(RunResult.WrongPhase), "never during prep");
            Assert.That(run.Prep.Dice.SpareFaces.Count, Is.EqualTo(1));
        }

        [Test]
        public void PlacedSparesAndTheSparesLeftAreSaved()
        {
            RunState run = OnTheMapWithSpares(DieFace.Of(FaceKind.Wild));
            run.Prep.Dice.AddSpare(DieFace.Of(FaceKind.Gilded, run.Prep.Classes[0]));
            Assert.That(run.PlaceSpare(0, 7), Is.EqualTo(RunResult.Ok));

            RunState loaded = LoadFromJson(Content, Json(run));

            Assert.That(loaded.Prep.Dice.SpareFaces, Is.EqualTo(run.Prep.Dice.SpareFaces));
            Assert.That(loaded.Prep.Dice.FaceOf(7), Is.EqualTo(DieFace.Of(FaceKind.Wild)));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }
    }
}
