using Autobattler.Simulation;
using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Hearts and a pending Fallen step survive a save, so quitting on the Fallen screen resumes there; saves from before hearts and retries still load.</summary>
    public class RunFallenSaveTests
    {
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());

        private static RunState Reload(RunState run)
        {
            return LoadFromJson(Content, Json(run));
        }

        private static RunState OnTheFallenStep()
        {
            return OnTheFallenStep(FightOutcome.Loss);
        }

        /// <summary>A rank 10 and a rank 2 unit fell (3 hearts) with 2 hearts left, so the player must choose.</summary>
        private static RunState OnTheFallenStep(FightOutcome outcome)
        {
            RunState run = WithHearts(RunTestPlay.StartWithoutLeader(Content, 1), Content, 2);
            run.MoveTo(run.Choices[0]);
            PlaceUnit(run, BoardSlot(0), 10);
            PlaceUnit(run, BoardSlot(1), 2);
            PlaceUnit(run, BoardSlot(2), 1);
            PlaceUnit(run, Slot.Bench(4), 3);
            run.ResolveFight(outcome, new[] { BoardSlot(0), BoardSlot(1) });
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            return run;
        }

        private static void AssertRefused(RunSaveData data)
        {
            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }

        [Test]
        public void TheHeartsLeftAfterAPaidFightComeBack()
        {
            RunState run = WithHearts(RunTestPlay.StartWithoutLeader(Content, 1), Content, 7);
            run.MoveTo(run.Choices[0]);
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, BoardSlot(1));
            run.ResolveFight(FightOutcome.Win, new[] { BoardSlot(1) });

            RunState loaded = Reload(run);

            Assert.That(loaded.Hearts, Is.EqualTo(6));
            Assert.That(loaded.Prep.Roster.Get(BoardSlot(1)), Is.Not.Null);
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [Test]
        public void APendingFallenStepComesBackWithItsChoices()
        {
            RunState run = OnTheFallenStep();
            run.BringBack(0);

            RunState loaded = Reload(run);

            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.Fallen));
            Assert.That(loaded.Fallen.Count, Is.EqualTo(2));
            Assert.That(loaded.Fallen[0].Slot, Is.EqualTo(BoardSlot(0)));
            Assert.That(loaded.Fallen[0].Unit.Rank, Is.EqualTo(10));
            Assert.That(loaded.Fallen[0].Choice, Is.EqualTo(FallenChoice.BringBack));
            Assert.That(loaded.Fallen[1].Choice, Is.EqualTo(FallenChoice.Undecided));
            Assert.That(loaded.Hearts, Is.EqualTo(run.Hearts), "hearts already paid stay paid");
            Assert.That(loaded.CurrentGroup, Is.Not.Null);
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [Test]
        public void ALoadedFallenStepPlaysOnExactlyLikeTheOriginal()
        {
            RunState run = OnTheFallenStep();
            RunState loaded = Reload(run);

            foreach (RunState state in new[] { run, loaded })
            {
                Assert.That(state.BringBack(0), Is.EqualTo(RunResult.Ok));
                Assert.That(state.LetGo(1), Is.EqualTo(RunResult.Ok));
                Assert.That(state.ConfirmFallen(), Is.EqualTo(RunResult.Ok));
            }

            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.Prep), "the lost stop is fought again");
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [Test]
        public void AFallenStepAfterAWinStillGoesOnLikeAWinAfterALoad()
        {
            RunState loaded = Reload(OnTheFallenStep(FightOutcome.Win));

            loaded.BringBack(0);
            loaded.LetGo(1);

            Assert.That(loaded.ConfirmFallen(), Is.EqualTo(RunResult.Ok));
            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void AnOldSaveWithWoundsDrawsAndAPastFallenStepStillLoadsAndPlaysOn()
        {
            RunState run = OnTheFallenStep();
            string json = Json(run)
                .Replace("\"xp\":", "\"wounded\":true,\"xp\":")
                .Replace("\"fightsLost\":", "\"fightsDrawn\":3,\"hadFallenStep\":true,\"fightsLost\":")
                .Replace(",\"fallenAfterWin\":false", string.Empty);
            Assert.That(json, Does.Contain("\"wounded\":true").And.Contain("\"fightsDrawn\":3").And.Not.Contain("fallenAfterWin"));

            RunState loaded = LoadFromJson(Content, json);

            Assert.That(Json(loaded), Is.EqualTo(Json(run)), "the old fields are ignored");
            Assert.That(Json(loaded), Does.Not.Contain("wounded").And.Not.Contain("fightsDrawn").And.Not.Contain("hadFallenStep"));
            loaded.BringBack(0);
            loaded.LetGo(1);
            Assert.That(loaded.ConfirmFallen(), Is.EqualTo(RunResult.Ok));
            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.Prep), "an old Fallen step always followed a loss");
        }

        [Test]
        public void TheSaveVersionIsNowSeventeen()
        {
            Assert.That(RunRules.SAVE_VERSION, Is.EqualTo(17));
            Assert.That(OnTheFallenStep().Save().version, Is.EqualTo(17));
        }

        [Test]
        public void ASaveWhoseFallenUnitsDoNotFitIsRefused()
        {
            RunSaveData noneButFallenPhase = OnTheFallenStep().Save();
            noneButFallenPhase.fallen = new FallenSaveData[0];
            AssertRefused(noneButFallenPhase);

            RunSaveData fallenButNotFallenPhase = OnTheFallenStep().Save();
            fallenButNotFallenPhase.phase = RunPhase.Prep;
            AssertRefused(fallenButNotFallenPhase);

            RunSaveData noList = OnTheFallenStep().Save();
            noList.fallen = null;
            AssertRefused(noList);

            RunSaveData slotTaken = OnTheFallenStep().Save();
            slotTaken.fallen[0].unit.column = 2;
            slotTaken.fallen[0].unit.row = 0;
            AssertRefused(slotTaken);

            RunSaveData sameSlot = OnTheFallenStep().Save();
            sameSlot.fallen[1].unit.column = sameSlot.fallen[0].unit.column;
            AssertRefused(sameSlot);

            RunSaveData fromTheBench = OnTheFallenStep().Save();
            fromTheBench.fallen[0].unit.onBench = true;
            fromTheBench.fallen[0].unit.benchIndex = 6;
            AssertRefused(fromTheBench);

            RunSaveData unknownChoice = OnTheFallenStep().Save();
            unknownChoice.fallen[0].choice = 9;
            AssertRefused(unknownChoice);

            RunSaveData impossibleUnit = OnTheFallenStep().Save();
            impossibleUnit.fallen[0].unit.rank = SimulationRules.MAX_RANK + 1;
            AssertRefused(impossibleUnit);
        }

        [Test]
        public void ASaveOfTheOldVersionIsStillRefused()
        {
            RunSaveData old = OnTheFallenStep().Save();
            old.version = 2;

            AssertRefused(old);
            Assert.That(JsonUtility.ToJson(old), Does.Contain("\"hearts\""));
        }
    }
}
