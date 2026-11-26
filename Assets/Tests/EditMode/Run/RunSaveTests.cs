using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Saving a run, loading it back, and playing on: a loaded run must be the run that was saved, in every phase.</summary>
    public class RunSaveTests
    {
        private static readonly RunContent Content = RunTestContent.Create();

        private static RunState Reload(RunState run)
        {
            return LoadFromJson(Content, Json(run));
        }

        private static RunSaveData SavedAtFirstPrep()
        {
            RunState run = RunState.Start(Content, 1);
            run.MoveTo(run.Choices[0]);
            return run.Save();
        }

        private static void AssertRefused(RunSaveData data)
        {
            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }

        [Test]
        public void AFreshRunComesBackIdentical()
        {
            RunState run = RunState.Start(Content, 12345);

            RunState loaded = Reload(run);

            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
            Assert.That(loaded.Seed, Is.EqualTo(12345));
            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(loaded.Position, Is.Null);
            Assert.That(loaded.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));
            Assert.That(loaded.Prep.Gold, Is.EqualTo(10));
        }

        [Test]
        public void ARunMidPrepKeepsItsStopShopUnitsAndGold()
        {
            RunState run = RunState.Start(Content, 5);
            run.MoveTo(run.Choices[1]);
            run.Prep.BuyCard(0);
            run.Prep.BuyCard(1);
            run.Prep.ToggleFreeze();
            run.Prep.MoveUnit(RunTestSupport.Bench(0), RunTestSupport.Board(3, 1));

            RunState loaded = Reload(run);

            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
            Assert.That(loaded.Position, Is.EqualTo(run.Position));
            Assert.That(loaded.CurrentGroup.Id, Is.EqualTo(run.CurrentGroup.Id));
            Assert.That(RunTestSupport.ShopText(loaded.Prep), Is.EqualTo(RunTestSupport.ShopText(run.Prep)));
            Assert.That(loaded.Prep.Gold, Is.EqualTo(run.Prep.Gold));
            Assert.That(loaded.Prep.Roster.Get(RunTestSupport.Board(3, 1))?.Entry.Id, Is.EqualTo(run.Prep.Roster.Get(RunTestSupport.Board(3, 1))?.Entry.Id));
        }

        [Test]
        public void AfterFightsHeartsAndStatsAreKept()
        {
            RunContent quiet = RunTestContent.Create(QuietEvent());
            RunState run = WithHearts(RunState.Start(quiet, 2), quiet, 7);
            run.MoveTo(run.Choices[0]);
            run.ResolveFight(FightOutcome.Loss);
            GoTo(run, StopType.Fight);
            run.ResolveFight(FightOutcome.Draw);
            GoTo(run, StopType.Fight);
            run.ResolveFight(FightOutcome.Win);

            RunState loaded = LoadFromJson(quiet, Json(run));

            Assert.That((run.FightsLost, run.FightsDrawn), Is.EqualTo((1, 1)));
            Assert.That(run.FightsWon, Is.GreaterThanOrEqualTo(1));
            Assert.That(loaded.Hearts, Is.EqualTo(7));
            Assert.That((loaded.Hearts, loaded.FightsWon, loaded.FightsLost, loaded.FightsDrawn), Is.EqualTo((run.Hearts, run.FightsWon, run.FightsLost, run.FightsDrawn)));
            Assert.That(loaded.FloorReached, Is.EqualTo(run.FloorReached));
            Assert.That(loaded.FightSeed, Is.EqualTo(run.FightSeed));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [Test]
        public void AnEliteRewardComesBackWithTheSameOffers()
        {
            RunState run = NewRun(3);
            GoTo(run, StopType.Elite);
            run.ResolveFight(FightOutcome.Win);

            RunState loaded = Reload(run);

            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.EliteReward));
            Assert.That(OfferIds(loaded), Is.EqualTo(OfferIds(run)));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [Test]
        public void AMerchantComesBackWithTheSameOffersAndTheOnesAlreadyBoughtGone()
        {
            RunState run = NewRun(3);
            GoTo(run, StopType.Merchant);
            run.Prep.AddGold(100);
            run.TakeOffer(1);

            RunState loaded = Reload(run);

            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.Merchant));
            Assert.That(loaded.Offers[1], Is.Null);
            Assert.That(OfferIds(loaded), Is.EqualTo(OfferIds(run)));
            Assert.That(loaded.TakeOffer(1), Is.EqualTo(RunResult.AlreadyTaken));
            Assert.That(loaded.TakeOffer(0), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void AnEventAndACampComeBackAtTheirStop()
        {
            RunState atEvent = NewRun(2, RunTestContent.DefaultEvents());
            GoTo(atEvent, StopType.Event);
            RunState atCamp = NewRun(2);
            GoTo(atCamp, StopType.Camp);

            RunState loadedEvent = Reload(atEvent);
            RunState loadedCamp = Reload(atCamp);

            Assert.That(loadedEvent.CurrentEvent.Id, Is.EqualTo(atEvent.CurrentEvent.Id));
            Assert.That(loadedEvent.Phase, Is.EqualTo(RunPhase.Event));
            Assert.That(loadedCamp.Phase, Is.EqualTo(RunPhase.Camp));
            Assert.That(Json(loadedEvent), Is.EqualTo(Json(atEvent)));
            Assert.That(Json(loadedCamp), Is.EqualTo(Json(atCamp)));
        }

        [TestCase(FightOutcome.Win)]
        [TestCase(FightOutcome.Loss)]
        public void AnEndedRunComesBackEnded(FightOutcome bossResult)
        {
            RunState run = NewRun(4);
            GoToBoss(run);
            PlaceUnit(run, BoardSlot(0));
            run.ResolveFight(bossResult, bossResult == FightOutcome.Loss ? new[] { BoardSlot(0) } : null);
            if (run.Phase == RunPhase.Fallen)
            {
                run.LetGo(0);
                run.ConfirmFallen();
            }

            RunState loaded = Reload(run);

            Assert.That(loaded.Status, Is.EqualTo(bossResult == FightOutcome.Win ? RunStatus.Won : RunStatus.Lost));
            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.Over));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [Test]
        public void ALoadedRunPlaysOnExactlyLikeTheOriginal()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                RunState run = NewRun(seed, RunTestContent.DefaultEvents());
                PlayActions(run, 14, seed);
                RunState loaded = Reload(run);

                for (int step = 0; step < 40 && run.Status == RunStatus.InProgress; step++)
                {
                    PlayActions(run, 1, step);
                    PlayActions(loaded, 1, step);
                    Assert.That(Json(loaded), Is.EqualTo(Json(run)), "seed " + seed + " step " + step);
                }
            }
        }

        [Test]
        public void EverySavePointOfAWholeRunLoadsBackIdentical()
        {
            for (int seed = 1; seed <= 4; seed++)
            {
                RunState run = NewRun(seed, RunTestContent.DefaultEvents());
                var snapshots = new List<string>();
                run.OnSavePoint += () => snapshots.Add(Json(run));

                PlayActions(run, 200, seed);

                Assert.That(snapshots.Count, Is.GreaterThan(10), "seed " + seed);
                foreach (string snapshot in snapshots)
                {
                    Assert.That(Json(LoadFromJson(Content, snapshot)), Is.EqualTo(snapshot), "seed " + seed);
                }
            }
        }

        [Test]
        public void ReloadingMidPrepGivesBackTheShopTheSavePointHad()
        {
            RunState run = RunState.Start(Content, 9);
            run.MoveTo(run.Choices[0]);
            string atPrepStart = Json(run);
            string shopAtStart = RunTestSupport.ShopText(run.Prep);
            run.Prep.Reroll();
            run.Prep.Reroll();

            RunState loaded = LoadFromJson(Content, atPrepStart);

            Assert.That(RunTestSupport.ShopText(loaded.Prep), Is.EqualTo(shopAtStart));
            Assert.That(loaded.Prep.Gold, Is.EqualTo(10));
        }

        [Test]
        public void TheShopRollsAfterALoadAreTheOnesTheOriginalWouldHaveRolled()
        {
            RunState run = RunState.Start(Content, 9);
            run.MoveTo(run.Choices[0]);
            RunState loaded = Reload(run);

            for (int i = 0; i < 5; i++)
            {
                run.Prep.Reroll();
                loaded.Prep.Reroll();
                Assert.That(RunTestSupport.ShopText(loaded.Prep), Is.EqualTo(RunTestSupport.ShopText(run.Prep)));
            }
        }

        [Test]
        public void AnEventsRandomUnitIsTheSameAfterALoad()
        {
            RunContent gift = RunTestContent.Create(RunTestContent.Event("gift", RunTestContent.Choice("take", EventEffect.RandomUnit(1)), RunTestContent.Choice("leave")));
            RunState run = RunState.Start(gift, 2);
            GoTo(run, StopType.Event);
            RunState loaded = LoadFromJson(gift, Json(run));

            run.ChooseEvent(0);
            loaded.ChooseEvent(0);

            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
            Assert.That(loaded.Prep.Roster.Get(RunTestSupport.Bench(0)), Is.Not.Null);
        }

        [Test]
        public void TheSaveIsPlainDataThatJsonKeepsEvenWhenWrittenTwice()
        {
            RunState run = NewRun(6);
            PlayActions(run, 20);

            string json = Json(run);
            string again = JsonUtility.ToJson(JsonUtility.FromJson<RunSaveData>(json));

            Assert.That(again, Is.EqualTo(json));
            Assert.That(json, Does.Contain("\"version\":" + RunRules.SAVE_VERSION));
        }

        [Test]
        public void AMerchantUnitsRankXpAndPlaceSurviveTheSave()
        {
            RunContent quiet = RunTestContent.Create(QuietEvent());
            RunState run = RunState.Start(quiet, 3);
            GoTo(run, StopType.Merchant);
            run.Prep.AddGold(100);
            UnitOffer offer = run.Offers[0];
            run.TakeOffer(0);
            run.Prep.MoveUnit(RunTestSupport.Bench(0), RunTestSupport.Board(2, 2));

            OwnedUnit unit = LoadFromJson(quiet, Json(run)).Prep.Roster.Get(RunTestSupport.Board(2, 2));

            Assert.That(unit.Entry.Id, Is.EqualTo(offer.Entry.Id));
            Assert.That(unit.Rank, Is.EqualTo(System.Math.Max(RunRules.MERCHANT_RANK, RunRules.RecruitRankAtPartyLevel(run.Prep.Party.Level))));
            Assert.That(unit.Xp, Is.EqualTo(0));
        }

        [Test]
        public void AMapRoundTripsThroughItsSaveData()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                ActMap map = ActMapGenerator.Generate(seed, Content);

                ActMap back = ActMap.FromSave(JsonUtility.FromJson<MapSaveData>(JsonUtility.ToJson(map.ToSave())));

                Assert.That(JsonUtility.ToJson(back.ToSave()), Is.EqualTo(JsonUtility.ToJson(map.ToSave())), "seed " + seed);
                Assert.That(MapProbe.Problems(back), Is.Empty, "seed " + seed);
            }
        }

        [Test]
        public void ASaveOfAnotherVersionIsRefused()
        {
            RunSaveData data = SavedAtFirstPrep();
            data.version = RunRules.SAVE_VERSION + 1;
            AssertRefused(data);
            data.version = 0;
            AssertRefused(data);
        }

        [Test]
        public void AVersionFourPartyProgressMigratesWithoutMutatingTheInputSave()
        {
            RunSaveData data = SavedAtFirstPrep();
            data.version = 4;
            data.prep.partyLevel = 4;
            data.prep.partyXp = 15;

            RunState loaded = RunState.Load(Content, data);

            Assert.That(loaded.Prep.Party.Level, Is.EqualTo(6));
            Assert.That(loaded.Prep.Party.Xp, Is.EqualTo(0));
            Assert.That(loaded.Save().version, Is.EqualTo(RunRules.SAVE_VERSION));
            Assert.That(data.version, Is.EqualTo(4));
            Assert.That(data.prep.partyLevel, Is.EqualTo(4));
            Assert.That(data.prep.partyXp, Is.EqualTo(15));
        }

        [Test]
        public void NothingToLoadIsRefused()
        {
            AssertRefused(null);
        }

        [Test]
        public void ASaveWithoutItsMapOrPrepStateIsRefused()
        {
            RunSaveData noMap = SavedAtFirstPrep();
            noMap.map = null;
            AssertRefused(noMap);

            RunSaveData noStops = SavedAtFirstPrep();
            noStops.map.stops = null;
            AssertRefused(noStops);

            RunSaveData noPrep = SavedAtFirstPrep();
            noPrep.prep = null;
            AssertRefused(noPrep);

            RunSaveData noOffers = SavedAtFirstPrep();
            noOffers.offers = null;
            AssertRefused(noOffers);
        }

        [Test]
        public void ASavedMapThatBreaksTheShapeRulesIsRefused()
        {
            RunSaveData missingBoss = SavedAtFirstPrep();
            System.Array.Resize(ref missingBoss.map.stops, missingBoss.map.stops.Length - 1);
            AssertRefused(missingBoss);

            RunSaveData badLink = SavedAtFirstPrep();
            badLink.map.stops[0].links = new[] { 99 };
            AssertRefused(badLink);

            RunSaveData noLinks = SavedAtFirstPrep();
            noLinks.map.stops[0].links = new int[0];
            AssertRefused(noLinks);

            RunSaveData badType = SavedAtFirstPrep();
            badType.map.stops[0].type = (StopType)99;
            AssertRefused(badType);

            RunSaveData outOfOrder = SavedAtFirstPrep();
            outOfOrder.map.stops[1].index = 5;
            AssertRefused(outOfOrder);
        }

        [Test]
        public void ASavedMapThatNamesContentTheRunDoesNotHaveIsRefused()
        {
            RunSaveData unknownGroup = SavedAtFirstPrep();
            unknownGroup.map.stops[0].groupId = "no-such-group";
            AssertRefused(unknownGroup);

            RunSaveData unknownUnit = SavedAtFirstPrep();
            unknownUnit.prep.shopCards[0] = "NoSuchUnit";
            AssertRefused(unknownUnit);

            RunSaveData unknownOwned = SavedAtFirstPrep();
            unknownOwned.prep.units = new[] { new UnitSaveData { unitId = "NoSuchUnit", rank = 1, onBench = true } };
            AssertRefused(unknownOwned);
        }

        [Test]
        public void ASaveWhosePhaseOrHeartsDoNotFitTheRunIsRefused()
        {
            RunSaveData wrongPhase = SavedAtFirstPrep();
            wrongPhase.phase = RunPhase.Merchant;
            AssertRefused(wrongPhase);

            RunSaveData negativeHearts = SavedAtFirstPrep();
            negativeHearts.hearts = -1;
            AssertRefused(negativeHearts);

            RunSaveData offTheMap = SavedAtFirstPrep();
            offTheMap.positionFloor = 40;
            AssertRefused(offTheMap);

            RunSaveData noPositionInPrep = SavedAtFirstPrep();
            noPositionInPrep.positionFloor = 0;
            AssertRefused(noPositionInPrep);
        }

        [Test]
        public void ASaveWithImpossiblePrepNumbersIsRefused()
        {
            RunSaveData negativeGold = SavedAtFirstPrep();
            negativeGold.prep.gold = -1;
            AssertRefused(negativeGold);

            RunSaveData badLevel = SavedAtFirstPrep();
            badLevel.prep.partyLevel = 9;
            AssertRefused(badLevel);

            RunSaveData badXp = SavedAtFirstPrep();
            badXp.prep.partyXp = 500;
            AssertRefused(badXp);

            RunSaveData repeatedClass = SavedAtFirstPrep();
            repeatedClass.prep.classes = new[] { 0, 0, 1, 2, 3, 4 };
            AssertRefused(repeatedClass);

            RunSaveData shortShop = SavedAtFirstPrep();
            shortShop.prep.shopCards = new[] { "Paladin1" };
            AssertRefused(shortShop);
        }

        [Test]
        public void ASaveWithUnitsInImpossibleSlotsIsRefused()
        {
            UnitSaveData unit = new UnitSaveData { unitId = "Paladin1", rank = 1, onBench = true, benchIndex = 0 };

            RunSaveData twoInOneSlot = SavedAtFirstPrep();
            twoInOneSlot.prep.units = new[] { unit, unit };
            AssertRefused(twoInOneSlot);

            RunSaveData offTheBench = SavedAtFirstPrep();
            offTheBench.prep.units = new[] { new UnitSaveData { unitId = "Paladin1", rank = 1, onBench = true, benchIndex = 8 } };
            AssertRefused(offTheBench);

            RunSaveData enemyHalf = SavedAtFirstPrep();
            enemyHalf.prep.units = new[] { new UnitSaveData { unitId = "Paladin1", rank = 1, onBench = false, column = 0, row = 3 } };
            AssertRefused(enemyHalf);

            RunSaveData rankTen = SavedAtFirstPrep();
            rankTen.prep.units = new[] { new UnitSaveData { unitId = "Paladin1", rank = 10, onBench = true } };
            AssertRefused(rankTen);

            RunSaveData xpPastTheRank = SavedAtFirstPrep();
            xpPastTheRank.prep.units = new[] { new UnitSaveData { unitId = "Paladin1", rank = 1, xp = 4, onBench = true } };
            AssertRefused(xpPastTheRank);
        }

        private static List<string> OfferIds(RunState run)
        {
            var ids = new List<string>();
            foreach (UnitOffer offer in run.Offers)
            {
                ids.Add(offer == null ? "-" : offer.Entry.Id + "@" + offer.Rank + "/" + offer.Price);
            }

            return ids;
        }
    }
}
