using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Saving and loading the Recruit dice: the tray's faces and the spare faces, the throw, the rolls left, this prep's Rethrows and an open Gear pick come back without a new throw, and a save from before version 18 is refused.</summary>
    public class DiceSaveTests
    {
        private static readonly UnitCatalog Catalog = WaveCatalog();
        private static readonly RunContent Content = RunTestContent.Create(RunTestPlay.QuietEvent());

        /// <summary>A first prep whose dice carry every run class (no basic faces), so any face can be carved.</summary>
        private static PrepState NewDicePrep()
        {
            PrepSaveData data = new PrepState(Catalog, 11, RICH).Save();
            FaceTestSupport.PutEveryClassOnEveryDie(data);
            PrepState prep = PrepState.Restore(Catalog, data);
            prep.Dice.Throw(prep.Act);
            return prep;
        }

        private static string Json(PrepState prep)
        {
            return JsonUtility.ToJson(prep.Save());
        }

        private static PrepState Restored(PrepState prep)
        {
            return PrepState.Restore(Catalog, JsonUtility.FromJson<PrepSaveData>(Json(prep)));
        }

        /// <summary>Every die's unit and face in the current throw, then the rolls left.</summary>
        private static string ThrowText(DiceTray dice)
        {
            var parts = new List<string>();
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                parts.Add((dice.CardAt(die)?.Id ?? "-") + "@" + dice.ThrownFaceAt(die));
            }

            parts.Add("rolls " + dice.RollsLeft);
            return string.Join(" ", parts);
        }

        private static string FacesText(DiceTray dice)
        {
            var faces = new List<string>();
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                faces.Add(dice.FaceClass(face).ToString());
            }

            return string.Join(" ", faces);
        }

        [Test]
        public void ADiceRunComesBackWithItsPlacedFacesSparesThrowRollsAndClaimedUnit()
        {
            PrepState prep = NewDicePrep();
            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.PassRoll(), Is.EqualTo(PrepResult.Ok));
            FaceTestSupport.SetFace(prep.Dice, 0, DieFace.Of(prep.Classes[1]), prep.Act);
            FaceTestSupport.SetFace(prep.Dice, 8, DieFace.Of(prep.Classes[1]), prep.Act);
            prep.Dice.AddSpare(DieFace.Of(FaceKind.Gilded, prep.Classes[4]));
            prep.Dice.AddSpare(DieFace.Of(FaceKind.BigTraining));

            PrepState loaded = Restored(prep);

            Assert.That(FacesText(loaded.Dice), Is.EqualTo(FacesText(prep.Dice)));
            Assert.That(loaded.Dice.FaceClass(0), Is.EqualTo(prep.Classes[1]));
            Assert.That(loaded.Dice.SpareFaces, Is.EqualTo(prep.Dice.SpareFaces));
            Assert.That(loaded.Dice.SpareFaces.Count, Is.EqualTo(4));
            Assert.That(ThrowText(loaded.Dice), Is.EqualTo(ThrowText(prep.Dice)));
            Assert.That(loaded.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 2));
            Assert.That(loaded.Roster.Get(Bench(0)).Entry, Is.Not.Null);
            Assert.That(Json(loaded), Is.EqualTo(Json(prep)));
        }

        [Test]
        public void ARetryPrepComesBackWithNoRollsAndNoThrow()
        {
            PrepState prep = NewDicePrep();
            prep.CompleteLostTry();

            PrepState loaded = Restored(prep);

            Assert.That(loaded.Dice.RollsLeft, Is.EqualTo(0));
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(loaded.Dice.CardAt(die), Is.Null);
            }

            Assert.That(loaded.PassRoll(), Is.EqualTo(PrepResult.NoRollsLeft));
        }

        [Test]
        public void TheThrowsAfterALoadAreTheThrowsWithoutIt()
        {
            PrepState prep = NewDicePrep();
            prep.PassRoll();
            PrepState loaded = Restored(prep);

            prep.PassRoll();
            loaded.PassRoll();
            Assert.That(ThrowText(loaded.Dice), Is.EqualTo(ThrowText(prep.Dice)));

            prep.Rethrow();
            loaded.Rethrow();
            Assert.That(ThrowText(loaded.Dice), Is.EqualTo(ThrowText(prep.Dice)));
        }

        [Test]
        public void ADiceRunLoadsWithoutThrowingAgain()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 3);

            RunState loaded = RunTestPlay.LoadFromJson(Content, RunTestPlay.Json(run));

            Assert.That(ThrowText(loaded.Prep.Dice), Is.EqualTo(ThrowText(run.Prep.Dice)));
            Assert.That(RunTestPlay.Json(loaded), Is.EqualTo(RunTestPlay.Json(run)));
        }

        [Test]
        public void AnOlderSaveIsRefused()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 3);
            RunSaveData data = run.Save();
            data.version = RunRules.MIN_SUPPORTED_SAVE_VERSION - 1;

            Assert.That(RunRules.SAVE_VERSION, Is.EqualTo(20));
            Assert.That(RunRules.MIN_SUPPORTED_SAVE_VERSION, Is.EqualTo(19));
            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }

        private static IEnumerable<TestCaseData> BadDiceFields()
        {
            yield return Bad("no faces", prep => prep.diceFaces = null);
            yield return Bad("17 faces", prep => Array.Resize(ref prep.diceFaces, DiceTray.FACE_COUNT - 1));
            yield return Bad("an unknown face class", prep => prep.diceFaces[4] = 99);
            yield return Bad("a face class outside the rotation", prep => prep.diceFaces[4] = ClassOutsideRotation(prep));
            yield return Bad("no throw cards", prep => prep.throwCards = null);
            yield return Bad("2 throw cards", prep => Array.Resize(ref prep.throwCards, RunRules.DICE_COUNT - 1));
            yield return Bad("an unknown thrown unit", prep => prep.throwCards[1] = "Nobody");
            yield return Bad("2 thrown faces", prep => Array.Resize(ref prep.throwFaces, RunRules.DICE_COUNT - 1));
            yield return Bad("a thrown face past 5", prep => prep.throwFaces[1] = RunRules.DIE_FACES);
            yield return Bad("a negative thrown face", prep => prep.throwFaces[1] = -1);
            yield return Bad("a unit of another class than its face", prep => prep.throwFaces[0] = (prep.throwFaces[0] + 1) % RunRules.DIE_FACES);
            yield return Bad("negative rolls", prep => prep.rollsLeft = -1);
            yield return Bad("too many rolls", prep => prep.rollsLeft = RunRules.DICE_FIRST_PREP_ROLLS + 1);
            yield return Bad("a throw with no rolls left", prep => prep.rollsLeft = 0);
            yield return Bad("no face kinds", prep => prep.diceFaceKinds = null);
            yield return Bad("an unknown face kind", prep => prep.diceFaceKinds[4] = 99);
            yield return Bad("three Gold faces on a die", prep => prep.diceFaceKinds[3] = prep.diceFaceKinds[4] = prep.diceFaceKinds[5] = (int)FaceKind.Gold);
            yield return Bad("a Gold die showing a unit", prep => prep.diceFaceKinds[prep.throwFaces[0]] = (int)FaceKind.Gold);
            yield return Bad("no thrown classes", prep => prep.throwClasses = null);
            yield return Bad("an unknown thrown class", prep => prep.throwClasses[1] = 99);
            yield return Bad("a Wild showing a unit of another class than it took", prep =>
            {
                prep.diceFaceKinds[prep.throwFaces[0]] = (int)FaceKind.Wild;
                prep.throwClasses[0] = ClassOutsideRotation(prep);
            });
            yield return Bad("no spare faces", prep => prep.spareFaces = null);
            yield return Bad("no spare face kinds", prep => prep.spareFaceKinds = null);
            yield return Bad("more spare kinds than classes", prep => prep.spareFaceKinds = new[] { (int)FaceKind.Wild });
            yield return Bad("an unknown spare face kind", prep =>
            {
                prep.spareFaces = new[] { 0 };
                prep.spareFaceKinds = new[] { 99 };
            });
            yield return Bad("a spare Class face outside the rotation", prep =>
            {
                prep.spareFaces = new[] { ClassOutsideRotation(prep) };
                prep.spareFaceKinds = new[] { (int)FaceKind.Class };
            });
            yield return Bad("no Gear pick", prep => prep.gearPickIds = null);
            yield return Bad("a Gear pick with an unknown piece", prep => prep.gearPickIds = new[] { "Nothing" });
            yield return Bad("a Gear pick of an ability piece", prep => prep.gearPickIds = new[] { RunTestContent.CHARM });
            yield return Bad("a Gear pick of 3", prep => prep.gearPickIds = new[] { RunTestContent.BLADE, RunTestContent.MAIL, RunTestContent.BLADE });
        }

        private static TestCaseData Bad(string name, Action<PrepSaveData> spoil)
        {
            return new TestCaseData(spoil).SetName("ADiceSaveWith " + name + " IsRefused");
        }

        private static int ClassOutsideRotation(PrepSaveData prep)
        {
            for (int unitClass = 0; unitClass < RunRules.CLASS_COUNT; unitClass++)
            {
                if (Array.IndexOf(prep.classes, unitClass) < 0)
                {
                    return unitClass;
                }
            }

            throw new InvalidOperationException("Every class is in the rotation.");
        }

        [Test]
        public void SpecialFacesAndAWildsClassComeBack()
        {
            PrepState prep = FaceTestSupport.PrepWithDice(FaceTestSupport.Face(FaceKind.Wild), FaceTestSupport.Face(FaceKind.Gold), FaceTestSupport.Face(FaceKind.Gilded, 2));
            FaceTestSupport.SetFace(prep.Dice, 5, DieFace.Of(FaceKind.Echo), prep.Act);
            FaceTestSupport.SetFace(prep.Dice, 7, DieFace.Of(FaceKind.Gear), prep.Act);

            PrepState loaded = PrepState.Restore(Catalog, JsonUtility.FromJson<PrepSaveData>(Json(prep)), RunTestContent.Gear());

            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                Assert.That(loaded.Dice.FaceOf(face), Is.EqualTo(prep.Dice.FaceOf(face)), "face " + face);
            }

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(loaded.Dice.ThrownClassAt(die), Is.EqualTo(prep.Dice.ThrownClassAt(die)), "die " + die);
                Assert.That(loaded.Dice.ComboAt(die), Is.EqualTo(prep.Dice.ComboAt(die)), "die " + die);
            }

            Assert.That(ThrowText(loaded.Dice), Is.EqualTo(ThrowText(prep.Dice)));
            Assert.That(Json(loaded), Is.EqualTo(Json(prep)));
        }

        [Test]
        public void TrainingFacesAndThisPrepsRethrowsComeBack()
        {
            PrepState prep = FaceTestSupport.PrepWithDice(FaceTestSupport.Face(FaceKind.Training), FaceTestSupport.Face(FaceKind.BigTraining), FaceTestSupport.ClassFace(0));
            Assert.That(prep.ToggleLock(0), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));

            PrepState loaded = PrepState.Restore(Catalog, JsonUtility.FromJson<PrepSaveData>(Json(prep)), RunTestContent.Gear());

            Assert.That(loaded.RethrowsThisPrep, Is.EqualTo(2));
            Assert.That(loaded.RethrowCost, Is.EqualTo(RunRules.RETHROW_COST + 2 * RunRules.RETHROW_COST_STEP));
            Assert.That(loaded.Dice.FaceOf(0).Kind, Is.EqualTo(FaceKind.Training));
            Assert.That(loaded.Dice.FaceOf(RunRules.DIE_FACES).Kind, Is.EqualTo(FaceKind.BigTraining));
            Assert.That(loaded.Dice.ThrownFace(0).Kind, Is.EqualTo(FaceKind.Training));
            Assert.That(ThrowText(loaded.Dice), Is.EqualTo(ThrowText(prep.Dice)));
            Assert.That(Json(loaded), Is.EqualTo(Json(prep)));
        }

        [Test]
        public void AnOpenGearPickComesBack()
        {
            PrepState prep = FaceTestSupport.PrepWithDice(FaceTestSupport.Face(FaceKind.Gear), FaceTestSupport.Face(FaceKind.Gear), FaceTestSupport.ClassFace(0));
            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.Ok));

            PrepState loaded = PrepState.Restore(Catalog, JsonUtility.FromJson<PrepSaveData>(Json(prep)), RunTestContent.Gear());

            Assert.That(loaded.GearPick, Is.EqualTo(prep.GearPick));
            Assert.That(loaded.GearPick.Count, Is.EqualTo(RunRules.GEAR_PICK_PIECES));
            Assert.That(loaded.ChooseGearPick(0), Is.EqualTo(PrepResult.Ok));
            Assert.That(loaded.Armory.Pieces, Is.EqualTo(new[] { prep.GearPick[0] }));
        }

        [TestCaseSource(nameof(BadDiceFields))]
        public void ABadDiceFieldIsRefused(Action<PrepSaveData> spoil)
        {
            RunSaveData data = RunTestPlay.StartWithoutLeader(Content, 3).Save();
            Assert.That(() => RunState.Load(Content, data), Throws.Nothing, "the unspoiled save loads");

            spoil(data.prep);

            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }
    }
}
