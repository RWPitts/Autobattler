using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Saving and restoring a prep state: everything that decides what the player can do next must come back, and the shop's random numbers must continue.</summary>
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

        /// <summary>A prep state in a busy state: bought, trained, fought, moved, frozen and levelled.</summary>
        private static PrepState Busy()
        {
            PrepState prep = NewTiered();
            prep.BuyXp();
            prep.BuyXp();
            string id = prep.Shop.CardAt(0).Id;
            BuyUnits(prep, id, 3);
            BuyUnits(prep, prep.Classes[1] + "1", 1);
            BuyUnits(prep, prep.Classes[2] + "1", 2);
            prep.MoveUnit(Bench(0), Board(4, 1));
            prep.MoveUnit(Bench(1), Board(0, 2));
            prep.TrainUnit(Bench(2), Board(4, 1));
            prep.CompleteFight(FightOutcome.Win);
            prep.BuyCard(FindCard(prep, prep.Classes[3] + "1"));
            prep.ToggleFreeze();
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
            Assert.That(restored.Party.Level, Is.EqualTo(prep.Party.Level));
            Assert.That(restored.Party.Xp, Is.EqualTo(prep.Party.Xp));
            Assert.That(restored.Shop.IsFrozen, Is.True);
            Assert.That(ShopText(restored), Is.EqualTo(ShopText(prep)));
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
                Assert.That(back?.SellPriceLimitForSave, Is.EqualTo(original?.SellPriceLimitForSave), slot + " resale cap");
            }

            Assert.That(restored.Roster.Get(Board(4, 1)).Rank, Is.EqualTo(5), "the trained unit");
            Assert.That(restored.Roster.Get(Board(4, 1)).Xp, Is.EqualTo(15), "its XP from training and the fight won");

            Assert.That(restored.Roster.BoardCount, Is.EqualTo(prep.Roster.BoardCount));
        }

        [Test]
        public void ACardAlreadyBoughtStaysEmpty()
        {
            PrepState prep = NewTiered();
            prep.BuyCard(1);

            PrepState restored = Restored(prep);

            Assert.That(restored.Shop.CardAt(1), Is.Null);
            Assert.That(restored.Shop.CardAt(0)?.Id, Is.EqualTo(prep.Shop.CardAt(0)?.Id));
        }

        [Test]
        public void ARestoredStateKeepsRollingTheShopsTheOriginalWould()
        {
            PrepState prep = Busy();
            PrepState restored = Restored(prep);

            for (int i = 0; i < 6; i++)
            {
                prep.Reroll();
                restored.Reroll();
                Assert.That(ShopText(restored), Is.EqualTo(ShopText(prep)), "reroll " + i);
                prep.CompleteFight(FightOutcome.Win);
                restored.CompleteFight(FightOutcome.Win);
                Assert.That(ShopText(restored), Is.EqualTo(ShopText(prep)), "refresh " + i);
            }

            Assert.That(Json(restored), Is.EqualTo(Json(prep)));
        }

        [Test]
        public void ATrainingAfterARestoreGivesTheSameResultAsInTheOriginal()
        {
            PrepState prep = NewTiered();
            string first = prep.Classes[0] + "1";
            BuyUnits(prep, first, 2);
            prep.MoveUnit(Bench(0), Board(1, 1));
            prep.CompleteFight(FightOutcome.Win);
            PrepState restored = Restored(prep);

            prep.TrainUnit(Bench(1), Board(1, 1));
            restored.TrainUnit(Bench(1), Board(1, 1));

            Assert.That(Json(restored), Is.EqualTo(Json(prep)));
            Assert.That(restored.Roster.Get(Board(1, 1))?.Rank, Is.EqualTo(3));
            Assert.That(restored.Roster.Get(Board(1, 1))?.Xp, Is.EqualTo(4), "the fight and training XP survive the restore");
        }

        [Test]
        public void ARestoredPartyLevelStillSetsTheBoardSize()
        {
            PrepState prep = NewTiered();
            prep.BuyXp();
            prep.BuyXp();
            prep.BuyXp();

            PrepState restored = Restored(prep);

            Assert.That(restored.Party.BoardSize, Is.EqualTo(prep.Party.BoardSize));
            Assert.That(restored.Party.XpToNext, Is.EqualTo(prep.Party.XpToNext));
        }

        [Test]
        public void NothingToRestoreIsRefused()
        {
            Assert.Throws<RunSaveException>(() => PrepState.Restore(Catalog, null));
        }

        [Test]
        public void ASavedShopOrUnitFromAnotherCatalogIsRefused()
        {
            PrepSaveData data = NewTiered().Save();
            var smaller = new UnitCatalog(new[] { new CatalogEntry("Only", 1, UnitClass.Paladin) });

            Assert.Throws<RunSaveException>(() => PrepState.Restore(smaller, data));
        }
    }
}
