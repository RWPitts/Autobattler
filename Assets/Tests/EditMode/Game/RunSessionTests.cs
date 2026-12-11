using System;
using System.IO;
using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks the run session: its save file follows the run (written at the save points, deleted when the run ends), Continue restores it, and a bad save is refused. Everything happens in a scratch folder.</summary>
    public class RunSessionTests
    {
        private const int SEED = 4242;

        private string folder;
        private RunSaveStore store;
        private RunSession session;
        private RunContentAsset contentAsset;

        [SetUp]
        public void InstallASessionOnAScratchFolder()
        {
            folder = Path.Combine(Path.GetTempPath(), "autobattler-tests-" + Guid.NewGuid().ToString("N"));
            store = new RunSaveStore(folder);
            contentAsset = AssetDatabase.LoadAssetAtPath<RunContentAsset>("Assets/Data/Run/Temp_RunContent.asset");
            session = new RunSession(contentAsset, store);
            RunSession.Install(session);
        }

        [TearDown]
        public void RemoveTheSessionAndTheFolder()
        {
            RunSession.Install(null);
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void ANewRunIsSavedAtOnce()
        {
            RunState run = session.StartNew(SEED);

            Assert.IsTrue(store.Exists);
            Assert.AreEqual(SaveStatus.Valid, session.CheckSave());
            Assert.AreSame(run, session.Active);
        }

        [Test]
        public void TutorialOpeningSurvivesReloadAndTeachesAChangeOfTarget()
        {
            RunState run = RunLeaderTestSupport.ChoosePlainLeader(session.StartNew(SEED, tutorial: true));
            run.MoveTo(run.Choices[0]);
            Assert.That(run.CurrentGroup.Id, Is.EqualTo(OpeningTutorial.RECRUIT_GROUP));
            Assert.That(session.TryContinue(out string problem), Is.True, problem);

            run = session.Active;
            int recruit = System.Array.FindIndex(run.Save().prep.throwCards, id => id == OpeningTutorial.RECRUIT_ID);
            Assert.That(recruit, Is.GreaterThanOrEqualTo(0));
            Assert.That(run.Prep.ClaimFace(recruit), Is.EqualTo(PrepResult.Ok));
            var ranged = Slot.Board(new Simulation.Cell(5, 0));
            Assert.That(run.Prep.MoveUnit(Slot.Bench(0), ranged), Is.EqualTo(PrepResult.Ok));
            Assert.That(run.Prep.Roster.BoardCount, Is.EqualTo(2));
            var allies = run.Prep.BuildTeam(contentAsset.Units.DefinitionOf);
            var enemy = run.CurrentGroup.BuildTeam(contentAsset.Units.DefinitionOf, 1);
            Assert.That(Simulation.BattleEngine.Simulate(run.FightSeed, allies, enemy).Winner,
                Is.EqualTo(Simulation.BattleWinner.TeamA));

            run.ResolveFight(FightOutcome.Win);
            run.MoveTo(run.Choices[0]);
            Assert.That(run.CurrentGroup.Id, Is.EqualTo(OpeningTutorial.POSITION_GROUP));
            enemy = run.CurrentGroup.BuildTeam(contentAsset.Units.DefinitionOf, 2);
            allies = run.Prep.BuildTeam(contentAsset.Units.DefinitionOf);
            int target = Simulation.FirstTargets.Of(allies, enemy)[allies.Placements.Count];
            Assert.That(allies.Placements[target].Cell, Is.EqualTo(ranged.Cell));

            var front = Slot.Board(new Simulation.Cell(5, 2));
            Assert.That(run.Prep.MoveUnit(Slot.Board(new Simulation.Cell(1, 2)), front), Is.EqualTo(PrepResult.Ok));
            allies = run.Prep.BuildTeam(contentAsset.Units.DefinitionOf);
            target = Simulation.FirstTargets.Of(allies, enemy)[allies.Placements.Count];
            Assert.That(allies.Placements[target].Cell, Is.EqualTo(front.Cell));
        }

        [Test]
        public void WithoutAFileTheSaveStatusIsNone()
        {
            Assert.AreEqual(SaveStatus.None, session.CheckSave());
        }

        [Test]
        public void ArrivingAtAStopWritesTheSave()
        {
            RunState run = RunLeaderTestSupport.ChoosePlainLeader(session.StartNew(SEED));

            run.MoveTo(run.Choices[0]);

            Assert.AreEqual(JsonUtility.ToJson(run.Save()), SavedJson());
        }

        [Test]
        public void AFightThatDoesNotEndTheRunWritesTheSave()
        {
            RunState run = RunLeaderTestSupport.ChoosePlainLeader(session.StartNew(SEED));
            run.MoveTo(run.Choices[0]);
            Assert.AreEqual(RunPhase.Prep, run.Phase);

            run.ResolveFight(FightOutcome.Win);

            Assert.AreEqual(RunPhase.ChooseStop, run.Phase);
            Assert.AreEqual(JsonUtility.ToJson(run.Save()), SavedJson());
        }

        [Test]
        public void ContinueRestoresTheRunTheFileHolds()
        {
            RunState run = RunLeaderTestSupport.ChoosePlainLeader(session.StartNew(SEED));
            run.MoveTo(run.Choices[0]);
            run.ResolveFight(FightOutcome.Win);
            string saved = SavedJson();

            var later = new RunSession(contentAsset, store);
            Assert.IsTrue(later.TryContinue(out string problem), problem);

            Assert.AreEqual(saved, JsonUtility.ToJson(later.Active.Save()));
            Assert.AreEqual(RunRules.STARTING_HEARTS, later.Active.Hearts);
        }

        [Test]
        public void QuittingOnTheFallenStepAndContinuingResumesThere()
        {
            RunState run = RunLeaderTestSupport.ChoosePlainLeader(session.StartNew(SEED));
            run.MoveTo(run.Choices[0]);
            run = ContinuedWithOneHeart();
            ClaimTwoUnits(run.Prep);
            var first = Slot.Board(new Autobattler.Simulation.Cell(0, 0));
            var second = Slot.Board(new Autobattler.Simulation.Cell(1, 0));
            run.Prep.MoveUnit(Slot.Bench(0), first);
            run.Prep.MoveUnit(Slot.Bench(1), second);
            run.ResolveFight(FightOutcome.Loss, new[] { first, second });
            run.BringBack(0);
            Assert.AreEqual(RunPhase.Fallen, run.Phase);
            string saved = SavedJson();

            var later = new RunSession(contentAsset, store);
            Assert.AreEqual(SaveStatus.Valid, later.CheckSave());
            Assert.IsTrue(later.TryContinue(out string problem), problem);

            Assert.AreEqual(RunPhase.Fallen, later.Active.Phase);
            Assert.AreEqual(2, later.Active.Fallen.Count);
            Assert.AreEqual(FallenChoice.BringBack, later.Active.Fallen[0].Choice);
            Assert.AreEqual(run.Hearts, later.Active.Hearts);
            Assert.AreEqual(saved, JsonUtility.ToJson(later.Active.Save()));
        }

        /// <summary>Claims dice that show a unit (passing a throw with none) until the first two bench slots are filled.</summary>
        private static void ClaimTwoUnits(PrepState prep)
        {
            while (prep.Roster.Get(Slot.Bench(1)) == null)
            {
                int die = System.Array.FindIndex(new[] { 0, 1, 2 }, each => prep.Dice.CardAt(each) != null);
                Assert.AreEqual(PrepResult.Ok, die >= 0 ? prep.ClaimFace(die) : prep.PassRoll());
            }
        }

        /// <summary>Rewrites the save with a single heart and continues it, so two units falling is more than the hearts can pay for.</summary>
        private RunState ContinuedWithOneHeart()
        {
            Assert.IsTrue(store.TryRead(out RunSaveData data, out string problem), problem);
            data.hearts = 1;
            store.Write(data);
            Assert.IsTrue(session.TryContinue(out problem), problem);
            return session.Active;
        }

        [Test]
        public void ASaveOfTheOlderVersionShowsTheOlderVersionMessage()
        {
            session.StartNew(SEED);
            store.TryRead(out RunSaveData data, out string _);
            data.version = 2;
            store.Write(data);

            Assert.AreEqual(SaveStatus.OldVersion, session.CheckSave());
        }

        [Test]
        public void ALostRunDeletesItsSave()
        {
            RunState run = RunLeaderTestSupport.ChoosePlainLeader(session.StartNew(SEED));

            PlayOut(run, FightOutcome.Loss);

            Assert.AreEqual(RunStatus.Lost, run.Status);
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.IsFalse(store.Exists);
            Assert.AreEqual(SaveStatus.None, session.CheckSave());
        }

        [Test]
        public void StartingANewRunReplacesTheOldSave()
        {
            session.StartNew(1);
            session.StartNew(2);

            store.TryRead(out RunSaveData data, out string _);

            Assert.AreEqual(2, data.seed);
        }

        [Test]
        public void AGarbageSaveIsInvalidAndCannotBeContinued()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(store.FilePath, "garbage");

            Assert.AreEqual(SaveStatus.Invalid, session.CheckSave());
            Assert.IsFalse(session.TryContinue(out string problem));
            Assert.IsNotEmpty(problem);
            Assert.IsNull(session.Active);
        }

        [Test]
        public void ASaveOfAnotherVersionIsInvalid()
        {
            RunSaveData data = RunState.Start(contentAsset.BuildContent(), SEED).Save();
            data.version = RunRules.SAVE_VERSION + 1;
            store.Write(data);

            Assert.AreEqual(SaveStatus.Invalid, session.CheckSave());
            Assert.IsFalse(session.TryContinue(out string _));
        }

        [Test]
        public void ASaveFromAnOlderVersionIsReportedAsOldAndCannotContinue()
        {
            RunSaveData data = RunState.Start(contentAsset.BuildContent(), SEED).Save();
            data.version = RunRules.SAVE_VERSION - 2;
            store.Write(data);

            Assert.AreEqual(SaveStatus.OldVersion, session.CheckSave());
            Assert.IsFalse(session.TryContinue(out string _));
            Assert.That(() => session.StartNew(SEED), Throws.Nothing, "a new run replaces the old file");
            Assert.AreEqual(SaveStatus.Valid, session.CheckSave());
        }

        [Test]
        public void ASaveWithAnUnknownEnemyGroupIsInvalid()
        {
            RunSaveData data = RunState.Start(contentAsset.BuildContent(), SEED).Save();
            data.map.stops[0].groupId = "no_such_group";
            store.Write(data);

            Assert.AreEqual(SaveStatus.Invalid, session.CheckSave());
        }

        [Test]
        public void AFailedContinueKeepsTheRunThatWasActive()
        {
            RunState run = session.StartNew(SEED);
            File.WriteAllText(store.FilePath, "garbage");

            Assert.IsFalse(session.TryContinue(out string _));

            Assert.AreSame(run, session.Active);
        }

        [Test]
        public void LeavingLetsGoOfTheRunButKeepsTheFile()
        {
            session.StartNew(SEED);

            session.Leave();

            Assert.IsNull(session.Active);
            Assert.IsTrue(store.Exists);
        }

        [Test]
        public void AbandoningTheRunEndsItAsALossDeletesTheSaveAndLetsGo()
        {
            RunState run = session.StartNew(SEED);

            session.Abandon();

            Assert.AreEqual(RunStatus.Lost, run.Status);
            Assert.IsNull(session.Active);
            Assert.IsFalse(store.Exists);
            Assert.AreEqual(SaveStatus.None, session.CheckSave());
        }

        [Test]
        public void AbandoningWithoutARunDoesNothing()
        {
            session.StartNew(SEED);
            session.Leave();

            session.Abandon();

            Assert.IsTrue(store.Exists);
        }

        [Test]
        public void InstallingNullClearsTheSessionOfTheGame()
        {
            RunSession.Install(null);

            Assert.IsNull(RunSession.Current);
        }

        private string SavedJson()
        {
            store.TryRead(out RunSaveData data, out string problem);
            Assert.IsNotNull(data, problem);
            return JsonUtility.ToJson(data);
        }

        /// <summary>
        /// Plays a run to its end with every fight ending the same way, taking the first choice anywhere. The player owns one
        /// unit, on the board, so a loss kills it and letting it go ends the run.
        /// </summary>
        private static void PlayOut(RunState run, FightOutcome outcome)
        {
            run.Prep.ClaimFace(0);
            var cell = Slot.Board(new Autobattler.Simulation.Cell(0, 0));
            run.Prep.MoveUnit(Slot.Bench(0), cell);
            for (int step = 0; step < 400 && run.Phase != RunPhase.Over; step++)
            {
                switch (run.Phase)
                {
                    case RunPhase.ChooseStop:
                        run.MoveTo(run.Choices[0]);
                        break;
                    case RunPhase.Prep:
                        var fallen = new System.Collections.Generic.List<Slot>();
                        if (outcome == FightOutcome.Loss && run.Prep.Roster.Get(cell) != null)
                        {
                            fallen.Add(cell);
                        }

                        run.ResolveFight(outcome, fallen);
                        break;
                    case RunPhase.Fallen:
                        for (int i = 0; i < run.Fallen.Count; i++)
                        {
                            run.LetGo(i);
                        }

                        run.ConfirmFallen();
                        break;
                    case RunPhase.EliteReward:
                        run.SkipReward();
                        break;
                    case RunPhase.Merchant:
                        run.LeaveMerchant();
                        break;
                    case RunPhase.Blacksmith:
                        run.LeaveBlacksmith();
                        break;
                    case RunPhase.Camp:
                        run.CampRest();
                        break;
                    case RunPhase.Event:
                        TakeAnEventChoice(run);
                        break;
                }
            }

            Assert.AreEqual(RunPhase.Over, run.Phase, "the run did not end");
        }

        private static void TakeAnEventChoice(RunState run)
        {
            for (int i = 0; i < run.CurrentEvent.Choices.Count; i++)
            {
                if (run.CheckEventChoice(i) == RunResult.Ok)
                {
                    run.ChooseEvent(i);
                    PlaceOpenFace(run);
                    return;
                }
            }

            Assert.Fail("an event had no choice to take");
        }

        /// <summary>A choice that gives a special face waits for its placement: put it on the first face that takes it.</summary>
        private static void PlaceOpenFace(RunState run)
        {
            for (int face = 0; run.PlacingFace.HasValue && face < DiceTray.FACE_COUNT; face++)
            {
                run.PlaceFace(face);
            }
        }
    }
}
