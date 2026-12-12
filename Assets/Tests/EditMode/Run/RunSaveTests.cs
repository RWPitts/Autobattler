using System.Collections.Generic;
using System.Linq;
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
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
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
            RunState run = RunTestPlay.StartWithoutLeader(Content, 12345);

            RunState loaded = Reload(run);

            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
            Assert.That(loaded.Seed, Is.EqualTo(12345));
            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(loaded.Position, Is.Null);
            Assert.That(loaded.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));
            Assert.That(loaded.Prep.Gold, Is.EqualTo(10));
        }

        [Test]
        public void ARunMidPrepKeepsItsStopDiceUnitsAndGold()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 5);
            run.MoveTo(run.Choices[1]);
            run.Prep.ClaimFace(0);
            run.Prep.ClaimFace(1);
            run.Prep.PassRoll();
            run.Prep.MoveUnit(RunTestSupport.Bench(0), RunTestSupport.Board(3, 1));

            RunState loaded = Reload(run);

            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
            Assert.That(loaded.Position, Is.EqualTo(run.Position));
            Assert.That(loaded.CurrentGroup.Id, Is.EqualTo(run.CurrentGroup.Id));
            Assert.That(RunTestSupport.DiceText(loaded.Prep), Is.EqualTo(RunTestSupport.DiceText(run.Prep)));
            Assert.That(loaded.Prep.Gold, Is.EqualTo(run.Prep.Gold));
            Assert.That(loaded.Prep.Roster.Get(RunTestSupport.Board(3, 1))?.Entry.Id, Is.EqualTo(run.Prep.Roster.Get(RunTestSupport.Board(3, 1))?.Entry.Id));
        }

        [Test]
        public void AfterFightsHeartsAndStatsAreKept()
        {
            RunContent quiet = RunTestContent.Create(QuietEvent());
            RunState run = WithHearts(RunTestPlay.StartWithoutLeader(quiet, 2), quiet, 7);
            run.MoveTo(run.Choices[0]);
            PlaceUnit(run, BoardSlot(0));
            run.ResolveFight(FightOutcome.Loss);
            run.ResolveFight(FightOutcome.Loss);
            run.ResolveFight(FightOutcome.Win);
            run.Prep.ReleaseUnit(BoardSlot(0));

            RunState loaded = LoadFromJson(quiet, Json(run));

            Assert.That((run.FightsWon, run.FightsLost), Is.EqualTo((1, 2)));
            Assert.That(loaded.Hearts, Is.EqualTo(8), "7 and the released unit's heart");
            Assert.That((loaded.Hearts, loaded.FightsWon, loaded.FightsLost), Is.EqualTo((run.Hearts, run.FightsWon, run.FightsLost)));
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
            foreach ((Slot slot, OwnedUnit _) in run.Prep.Roster.Occupied())
            {
                run.Prep.Roster.Remove(slot);
            }

            run.ResolveFight(bossResult);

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
        public void ReloadingMidPrepGivesBackTheDiceTheSavePointHad()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 9);
            run.MoveTo(run.Choices[0]);
            string atPrepStart = Json(run);
            string diceAtStart = RunTestSupport.DiceText(run.Prep);
            run.Prep.Rethrow();
            run.Prep.Rethrow();

            RunState loaded = LoadFromJson(Content, atPrepStart);

            Assert.That(RunTestSupport.DiceText(loaded.Prep), Is.EqualTo(diceAtStart));
            Assert.That(loaded.Prep.Gold, Is.EqualTo(10));
        }

        [Test]
        public void TheThrowsAfterALoadAreTheOnesTheOriginalWouldHaveThrown()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 9);
            run.MoveTo(run.Choices[0]);
            RunState loaded = Reload(run);

            for (int i = 0; i < 5; i++)
            {
                run.Prep.Rethrow();
                loaded.Prep.Rethrow();
                Assert.That(RunTestSupport.DiceText(loaded.Prep), Is.EqualTo(RunTestSupport.DiceText(run.Prep)));
            }
        }

        [Test]
        public void AnEventsRandomUnitIsTheSameAfterALoad()
        {
            RunContent gift = RunTestContent.Create(RunTestContent.Event("gift", RunTestContent.Choice("take", EventEffect.RandomUnit(1)), RunTestContent.Choice("leave")));
            RunState run = RunTestPlay.StartWithoutLeader(gift, 2);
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
        public void APieceBoughtFromTheMerchantSurvivesTheSaveInTheArmory()
        {
            RunContent quiet = RunTestContent.Create(QuietEvent());
            RunState run = RunTestPlay.StartWithoutLeader(quiet, 3);
            GoTo(run, StopType.Merchant);
            run.Prep.AddGold(100);
            OwnedGear piece = run.Offers[0].Piece;
            run.TakeOffer(0);

            RunState loaded = LoadFromJson(quiet, Json(run));

            Assert.That(loaded.Prep.Armory.Pieces, Does.Contain(piece));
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
        public void ASaveOfVersion19LoadsWithNoAscensionAndTheSlotsItsLevelsGive()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            run.MoveTo(run.Choices[0]);
            run.Prep.AcquireUnit(Content.Units.Entries.First(e => run.Prep.Classes.Contains(e.Class)), RunRules.THIRD_SLOT_LEVEL, 0);
            string json = Json(run)
                .Replace("\"version\":" + RunRules.SAVE_VERSION, "\"version\":19")
                .Replace(",\"ascension\":0", "")
                .Replace(",\"slots\":3", ",\"slots\":1");
            Assert.That(json, Does.Not.Contain("ascension"));
            Assert.That(json, Does.Contain("\"slots\":1"));

            RunState loaded = LoadFromJson(Content, json);

            OwnedUnit unit = loaded.Prep.Roster.Occupied().Select(occupied => occupied.Unit).Single(u => u.Rank == RunRules.THIRD_SLOT_LEVEL);
            Assert.That(unit.Picks.Ascended, Is.Null);
            Assert.That(unit.Slots, Is.EqualTo(RunRules.MAX_SLOTS));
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
            unknownUnit.prep.throwCards[0] = "NoSuchUnit";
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

            RunSaveData repeatedClass = SavedAtFirstPrep();
            repeatedClass.prep.classes = new[] { 0, 0, 1, 2, 3, 4 };
            AssertRefused(repeatedClass);

            RunSaveData shortThrow = SavedAtFirstPrep();
            shortThrow.prep.throwCards = new[] { "Paladin1" };
            AssertRefused(shortThrow);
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
            foreach (GearOffer offer in run.Offers)
            {
                ids.Add(offer == null ? "-" : offer.Piece + "@" + offer.Price);
            }

            return ids;
        }
    }
}
