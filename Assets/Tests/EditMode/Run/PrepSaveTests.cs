using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Saving and restoring a prep state: everything that decides what the player can do next must come back, and the dice's random numbers must continue.</summary>
    public class PrepSaveTests
    {
        private static readonly UnitCatalog Catalog = TieredCatalog();

        private static PrepState NewTiered(int seed = 11, int gold = RICH)
        {
            return new PrepState(Catalog, seed, gold);
        }

        private static string Json(PrepState prep)
        {
            return JsonUtility.ToJson(prep.Save());
        }

        private static PrepState Restored(PrepState prep)
        {
            return PrepState.Restore(Catalog, JsonUtility.FromJson<PrepSaveData>(Json(prep)));
        }

        /// <summary>A prep state in a busy state: recruited, trained, fought, moved and a roll passed.</summary>
        private static PrepState Busy()
        {
            PrepState prep = NewTiered();
            string id = prep.Dice.CardAt(0).Id;
            RecruitUnits(prep, id, 3);
            RecruitUnits(prep, prep.Classes[1] + "1", 1);
            RecruitUnits(prep, prep.Classes[2] + "1", 2);
            prep.MoveUnit(Bench(0), Board(4, 1));
            prep.MoveUnit(Bench(1), Board(0, 2));
            prep.TrainUnit(Bench(2), Board(4, 1));
            prep.CompleteFight(FightOutcome.Win);
            RecruitUnit(prep, prep.Classes[3] + "1");
            prep.PassRoll();
            return prep;
        }

        [Test]
        public void AFreshPrepStateComesBackIdentical()
        {
            PrepState prep = NewTiered();

            Assert.That(Json(Restored(prep)), Is.EqualTo(Json(prep)));
        }

        [Test]
        public void ABusyPrepStateComesBackIdentical()
        {
            PrepState prep = Busy();

            PrepState restored = Restored(prep);

            Assert.That(Json(restored), Is.EqualTo(Json(prep)));
            Assert.That(restored.Gold, Is.EqualTo(prep.Gold));
            Assert.That(DiceText(restored), Is.EqualTo(DiceText(prep)));
            Assert.That(restored.Classes, Is.EqualTo(prep.Classes));
        }

        [Test]
        public void EveryUnitKeepsItsRankXpAndSlot()
        {
            PrepState prep = Busy();

            PrepState restored = Restored(prep);

            foreach (Slot slot in new[] { Bench(0), Bench(2), Bench(3), Bench(5), Board(4, 1), Board(0, 2) })
            {
                OwnedUnit original = prep.Roster.Get(slot);
                OwnedUnit back = restored.Roster.Get(slot);
                Assert.That(back?.Entry.Id, Is.EqualTo(original?.Entry.Id), slot.ToString());
                Assert.That(back?.Rank, Is.EqualTo(original?.Rank), slot.ToString());
                Assert.That(back?.Xp, Is.EqualTo(original?.Xp), slot.ToString());
                Assert.That(back?.JoinRank, Is.EqualTo(original?.JoinRank), slot.ToString());
            }

            Assert.That(restored.Roster.Get(Board(4, 1)).Rank, Is.EqualTo(2), "the trained unit");
            Assert.That(restored.Roster.Get(Board(4, 1)).Xp, Is.EqualTo(RunRules.WIN_UNIT_XP), "its XP over level 2 from the fight won");

            Assert.That(restored.Roster.BoardCount, Is.EqualTo(prep.Roster.BoardCount));
        }

        [Test]
        public void ARestoredStateKeepsThrowingTheDiceTheOriginalWould()
        {
            PrepState prep = Busy();
            PrepState restored = Restored(prep);

            for (int i = 0; i < 6; i++)
            {
                prep.Rethrow();
                restored.Rethrow();
                Assert.That(DiceText(restored), Is.EqualTo(DiceText(prep)), "rethrow " + i);
                prep.CompleteFight(FightOutcome.Win);
                restored.CompleteFight(FightOutcome.Win);
                Assert.That(DiceText(restored), Is.EqualTo(DiceText(prep)), "fight " + i);
            }

            Assert.That(Json(restored), Is.EqualTo(Json(prep)));
        }

        [Test]
        public void ATrainingAfterARestoreGivesTheSameResultAsInTheOriginal()
        {
            PrepState prep = NewTiered();
            string first = prep.Classes[0] + "1";
            RecruitUnits(prep, first, 2);
            prep.MoveUnit(Bench(0), Board(1, 1));
            prep.CompleteFight(FightOutcome.Win);
            PrepState restored = Restored(prep);

            prep.TrainUnit(Bench(1), Board(1, 1));
            restored.TrainUnit(Bench(1), Board(1, 1));

            Assert.That(Json(restored), Is.EqualTo(Json(prep)));
            Assert.That(restored.Roster.Get(Board(1, 1))?.Rank, Is.EqualTo(2));
            Assert.That(restored.Roster.Get(Board(1, 1))?.Xp, Is.EqualTo(RunRules.WIN_UNIT_XP), "the fight and training XP survive the restore");
        }

        [Test]
        public void ARestoredUnitKeepsTheLevelItJoinedAtSoTrainingStillHandsOverOnlyItsEarnedXp()
        {
            PrepState prep = NewTiered();
            string first = prep.Classes[0] + "1";
            prep.AcquireUnit(FindFace(prep, first), 3, 0);
            prep.MoveUnit(Bench(0), Board(1, 1));
            prep.CompleteFight(FightOutcome.Win);

            OwnedUnit back = Restored(prep).Roster.Get(Board(1, 1));

            Assert.That(back.JoinRank, Is.EqualTo(3));
            Assert.That(back.EarnedXp, Is.EqualTo(RunRules.WIN_UNIT_XP));
            Assert.That(Restored(prep).BoardSize, Is.EqualTo(RunRules.ActBoardSize(RunRules.CURRENT_ACT)));
        }

        [Test]
        public void ASavedUnitThatJoinedAboveItsLevelIsRefused()
        {
            PrepState prep = NewTiered();
            RecruitUnits(prep, prep.Classes[0] + "1", 1);
            PrepSaveData data = prep.Save();
            data.units[0].joinRank = data.units[0].rank + 1;

            Assert.Throws<RunSaveException>(() => PrepState.Restore(Catalog, data));
        }

        [Test]
        public void NothingToRestoreIsRefused()
        {
            Assert.Throws<RunSaveException>(() => PrepState.Restore(Catalog, null));
        }

        [Test]
        public void ASavedThrowOrUnitFromAnotherCatalogIsRefused()
        {
            PrepSaveData data = NewTiered().Save();
            var smaller = new UnitCatalog(new[] { new CatalogEntry("Only", 1, UnitClass.Paladin) });

            Assert.Throws<RunSaveException>(() => PrepState.Restore(smaller, data));
        }
    }
}
