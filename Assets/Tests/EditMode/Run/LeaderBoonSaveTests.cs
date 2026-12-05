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
        public void APendingBannerCarveStaysPending()
        {
            RunState loaded = RoundTrip(StartWithLeader(LeaderKind.BannerBearer));

            Assert.That(loaded.IsBannerCarvePending, Is.True);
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
            Assert.That(loaded.Prep.Party.BoardSize, Is.EqualTo(RunRules.BoardSize(1) + RunRules.WIDER_RANKS_BOARD_BONUS));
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
