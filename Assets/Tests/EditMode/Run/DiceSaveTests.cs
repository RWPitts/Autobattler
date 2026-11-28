using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Saving and loading a Dice run: the mode, the carved faces, the throw and the rolls left come back without a new throw, a Shop save is unchanged and a save from version 6 still loads.</summary>
    public class DiceSaveTests
    {
        private static readonly UnitCatalog Catalog = TieredCatalog();
        private static readonly RunContent Content = RunTestContent.Create(RunTestPlay.QuietEvent());

        private static PrepState NewDicePrep()
        {
            return new PrepState(Catalog, 11, RICH, RunMode.Dice);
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
        public void ADiceRunComesBackWithItsCarvedFacesThrowRollsAndClaimedUnit()
        {
            PrepState prep = NewDicePrep();
            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.PassRoll(), Is.EqualTo(PrepResult.Ok));
            prep.Dice.Carve(prep.Classes[1], 0, 8, prep.Party.Level);

            PrepState loaded = Restored(prep);

            Assert.That(loaded.Mode, Is.EqualTo(RunMode.Dice));
            Assert.That(loaded.Shop, Is.Null);
            Assert.That(FacesText(loaded.Dice), Is.EqualTo(FacesText(prep.Dice)));
            Assert.That(loaded.Dice.FaceClass(0), Is.EqualTo(prep.Classes[1]));
            Assert.That(ThrowText(loaded.Dice), Is.EqualTo(ThrowText(prep.Dice)));
            Assert.That(loaded.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 2));
            Assert.That(loaded.Roster.Get(Bench(0)).SellPrice, Is.EqualTo(0));
            Assert.That(Json(loaded), Is.EqualTo(Json(prep)));
        }

        [Test]
        public void AClaimedUnitIsSavedWithALimitOfZero()
        {
            PrepState prep = NewDicePrep();
            prep.ClaimFace(1);

            UnitSaveData saved = prep.Save().units[0];

            Assert.That(saved.hasSellPriceLimit, Is.True);
            Assert.That(saved.sellPriceLimit, Is.EqualTo(0));
        }

        [Test]
        public void ABossRetryPrepComesBackWithNoRollsAndNoThrow()
        {
            PrepState prep = NewDicePrep();
            prep.CompleteFight(FightOutcome.Loss, grantRolls: false);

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
            RunState run = RunState.Start(Content, 3, RunMode.Dice);

            RunState loaded = RunTestPlay.LoadFromJson(Content, RunTestPlay.Json(run));

            Assert.That(loaded.Prep.Mode, Is.EqualTo(RunMode.Dice));
            Assert.That(ThrowText(loaded.Prep.Dice), Is.EqualTo(ThrowText(run.Prep.Dice)));
            Assert.That(RunTestPlay.Json(loaded), Is.EqualTo(RunTestPlay.Json(run)));
        }

        [Test]
        public void AShopRunComesBackUnchanged()
        {
            RunState run = RunState.Start(Content, 3);
            run.MoveTo(run.Choices[0]);

            RunState loaded = RunTestPlay.LoadFromJson(Content, RunTestPlay.Json(run));

            Assert.That(loaded.Prep.Mode, Is.EqualTo(RunMode.Shop));
            Assert.That(loaded.Prep.Dice, Is.Null);
            Assert.That(ShopText(loaded.Prep), Is.EqualTo(ShopText(run.Prep)));
            Assert.That(RunTestPlay.Json(loaded), Is.EqualTo(RunTestPlay.Json(run)));
        }

        [Test]
        public void AVersionSixSaveLoadsAsAShopRunWithItsOldSellLimits()
        {
            RunState run = RunState.Start(Content, 3);
            run.MoveTo(run.Choices[0]);
            RunSaveData data = run.Save();
            data.version = 6;
            data.prep.units = new[]
            {
                new UnitSaveData { unitId = "Paladin1", rank = 1, sellPriceLimit = 2, onBench = true, benchIndex = 0 },
                new UnitSaveData { unitId = "Paladin1", rank = 1, sellPriceLimit = 0, onBench = true, benchIndex = 1 },
            };
            string json = Regex.Replace(JsonUtility.ToJson(data), ",\"(mode|diceFaces|throwCards|throwFaces|rollsLeft|hasSellPriceLimit)\":(\\[[^\\]]*\\]|[^,}\\]]*)", string.Empty);
            Assert.That(json, Does.Not.Contain("diceFaces").And.Not.Contain("hasSellPriceLimit").And.Not.Contain("\"mode\""));

            RunState loaded = RunTestPlay.LoadFromJson(Content, json);

            Assert.That(loaded.Prep.Mode, Is.EqualTo(RunMode.Shop));
            Assert.That(loaded.Prep.Shop, Is.Not.Null);
            Assert.That(loaded.Prep.Roster.Get(Bench(0)).HasSellPriceLimit, Is.True);
            Assert.That(loaded.Prep.Roster.Get(Bench(0)).SellPriceLimitForSave, Is.EqualTo(2));
            Assert.That(loaded.Prep.Roster.Get(Bench(1)).HasSellPriceLimit, Is.False);
            Assert.That(loaded.Save().version, Is.EqualTo(RunRules.SAVE_VERSION));
        }

        private static IEnumerable<TestCaseData> BadDiceFields()
        {
            yield return Bad("an unknown mode", prep => prep.mode = 2);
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

        [TestCaseSource(nameof(BadDiceFields))]
        public void ABadDiceFieldIsRefused(Action<PrepSaveData> spoil)
        {
            RunSaveData data = RunState.Start(Content, 3, RunMode.Dice).Save();
            Assert.That(() => RunState.Load(Content, data), Throws.Nothing, "the unspoiled save loads");

            spoil(data.prep);

            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }
    }
}
