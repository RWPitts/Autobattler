using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.LeaderBoonTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>A save keeps the leader, the boons, the open leader and boon picks and a Long Rest camp's choices, and refuses ones the rules could not make.</summary>
    public class LeaderBoonSaveTests
    {
        [Test]
        public void AnOpenLeaderPickKeepsItsOffers()
        {
            RunState run = RunState.Start(Content, 4);

            RunState loaded = RoundTrip(run);

            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.LeaderPick));
            Assert.That(loaded.LeaderOffers, Is.EqualTo(run.LeaderOffers));
        }

        [Test]
        public void APendingCaptainPickKeepsItsUnits()
        {
            RunState run = StartWithLeader(LeaderKind.Captain);

            RunState loaded = RoundTrip(run);

            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.LeaderPick));
            Assert.That(loaded.CaptainOffers, Is.EqualTo(run.CaptainOffers));
            Assert.That(loaded.ChooseCaptainUnit(0), Is.EqualTo(RunResult.Ok));
            Assert.That(loaded.Prep.Roster.Get(Slot.Bench(0)).Entry.Id, Is.EqualTo(run.CaptainOffers[0].Id));
        }

        [Test]
        public void APendingBannerClassStaysPending()
        {
            RunState loaded = RoundTrip(StartWithLeader(LeaderKind.BannerBearer));

            Assert.That(loaded.IsBannerFacesPending, Is.True);
            Assert.That(loaded.Prep.Bonuses.Leader, Is.EqualTo(LeaderKind.BannerBearer));
        }

        [Test]
        public void AnOpenBoonPickKeepsItsCardsAndItsUsedReroll()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            RunTestPlay.GoTo(run, stop => stop.Id.Floor == RunRules.FIRST_BOON_PICK_FLOOR, "floor 3");
            RunTestPlay.LeaveStop(run);
            run.RerollBoons();

            RunState loaded = RoundTrip(run);

            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.BoonPick));
            Assert.That(loaded.BoonOffers, Is.EqualTo(run.BoonOffers));
            Assert.That(loaded.CanRerollBoons, Is.False);
            Assert.That(loaded.RerollBoons(), Is.EqualTo(RunResult.RerollUsed));
        }

        [Test]
        public void ALongRestCampKeepsTheChoiceMade()
        {
            RunState run = StartWithBoon(BoonKind.LongRest);
            RunTestPlay.GoTo(run, StopType.Camp);
            run.CampRest();

            RunState loaded = RoundTrip(run);

            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.Camp));
            Assert.That(loaded.CampChoicesMade, Is.EqualTo(new[] { CampChoice.Rest }));
            Assert.That(loaded.CampRest(), Is.EqualTo(RunResult.InvalidChoice));
        }

        [Test]
        public void TheLeaderAndBoonsCarryOnAfterLoading()
        {
            RunState run = StartWithLeader(LeaderKind.Drillmaster);
            Take(run.Prep.Bonuses, BoonKind.WiderRanks);

            RunState loaded = RoundTrip(run);

            Assert.That(loaded.Prep.Bonuses.Leader, Is.EqualTo(LeaderKind.Drillmaster));
            Assert.That(loaded.Prep.Bonuses.Boons, Is.EqualTo(run.Prep.Bonuses.Boons));
            Assert.That(loaded.Prep.BoardSize, Is.EqualTo(RunRules.ActBoardSize(RunRules.CURRENT_ACT) + RunRules.WIDER_RANKS_BOARD_BONUS));
        }

        [Test]
        public void ASaveWithAPicksTwoAndThreeBoonFirstIsRefused()
        {
            RunSaveData data = RunTestPlay.StartWithoutLeader(Content, 1).Save();
            data.boons = new[] { BoonKind.WiderRanks };

            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }

        [Test]
        public void ASaveWithBoonOffersOffTheBoonPickIsRefused()
        {
            RunSaveData data = RunTestPlay.StartWithoutLeader(Content, 1).Save();
            data.boonOffers = new[] { BoonKind.Mentor, BoonKind.Retrain, BoonKind.LongRest };

            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }

        [Test]
        public void ASaveWithARepeatedBoonIsRefused()
        {
            RunSaveData data = RunTestPlay.StartWithoutLeader(Content, 1).Save();
            data.boons = new[] { BoonKind.Mentor, BoonKind.Mentor };

            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }

        [Test]
        public void LoadedDiceUsedFreeRethrowStaysUsedAfterALoad()
        {
            RunState run = StartWithBoon(BoonKind.LoadedDice);
            Assert.That(run.Prep.Rethrow(), Is.EqualTo(PrepResult.Ok));

            RunState loaded = RoundTrip(run);

            Assert.That(loaded.Prep.RethrowsThisPrep, Is.EqualTo(1));
            Assert.That(loaded.Prep.RethrowCost, Is.EqualTo(RunRules.RETHROW_COST));
        }

        [Test]
        public void GildedPathHalfPickedGoesOnAfterALoad()
        {
            RunState run = AtGildedPathPick();
            run.ChooseBoon(0);
            UnitClass first = run.Prep.Classes[0];
            Assert.That(run.PickGildedPathClass(first), Is.EqualTo(RunResult.Ok));

            RunState loaded = RoundTrip(run);

            Assert.That(loaded.GildedPathLeft, Is.EqualTo(1));
            Assert.That(loaded.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(FaceKind.Gilded, first) }));
            Assert.That(loaded.MoveTo(loaded.Choices[0]), Is.EqualTo(RunResult.FacePicksLeft));
            Assert.That(loaded.PickGildedPathClass(loaded.Prep.Classes[3]), Is.EqualTo(RunResult.Ok));
            Assert.That(loaded.MoveTo(loaded.Choices[0]), Is.EqualTo(RunResult.Ok));
        }

        [TestCase(RunRules.GILDED_PATH_FACES + 1, true)]
        [TestCase(-1, true)]
        [TestCase(1, false)]
        public void ASaveWithGildedPathFacesThatDoNotFitIsRefused(int left, bool hasBoon)
        {
            RunState run = hasBoon ? AtGildedPathPick() : RunTestPlay.StartWithoutLeader(Content, 1);
            if (hasBoon)
            {
                run.ChooseBoon(0);
            }

            RunSaveData data = run.Save();
            data.gildedPathLeft = left;

            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }

        /// <summary>Saves the run as the game's JSON and loads it back, checking that the loaded run saves the same text.</summary>
        private static RunState RoundTrip(RunState run)
        {
            string json = RunTestPlay.Json(run);
            RunState loaded = RunTestPlay.LoadFromJson(Content, json);
            Assert.That(JsonUtility.ToJson(loaded.Save()), Is.EqualTo(json));
            return loaded;
        }
    }
}
