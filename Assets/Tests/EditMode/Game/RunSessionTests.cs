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
        public void WithoutAFileTheSaveStatusIsNone()
        {
            Assert.AreEqual(SaveStatus.None, session.CheckSave());
        }

        [Test]
        public void ArrivingAtAStopWritesTheSave()
        {
            RunState run = session.StartNew(SEED);

            run.MoveTo(run.Choices[0]);

            Assert.AreEqual(JsonUtility.ToJson(run.Save()), SavedJson());
        }

        [Test]
        public void AFightThatDoesNotEndTheRunWritesTheSave()
        {
            RunState run = session.StartNew(SEED);
            run.MoveTo(run.Choices[0]);
            Assert.AreEqual(RunPhase.Prep, run.Phase);

            run.ResolveFight(FightOutcome.Win);

            Assert.AreEqual(RunPhase.ChooseStop, run.Phase);
            Assert.AreEqual(JsonUtility.ToJson(run.Save()), SavedJson());
        }

        [Test]
        public void ContinueRestoresTheRunTheFileHolds()
        {
            RunState run = session.StartNew(SEED);
            run.MoveTo(run.Choices[0]);
            run.ResolveFight(FightOutcome.Loss);
            string saved = SavedJson();

            var later = new RunSession(contentAsset, store);
            Assert.IsTrue(later.TryContinue(out string problem), problem);

            Assert.AreEqual(saved, JsonUtility.ToJson(later.Active.Save()));
            Assert.AreEqual(3, later.Active.Lives);
        }

        [Test]
        public void ALostRunDeletesItsSave()
        {
            RunState run = session.StartNew(SEED);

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
            data.version = RunRules.SAVE_VERSION - 1;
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

        /// <summary>Plays a run to its end with every fight ending the same way, taking the first choice anywhere.</summary>
        private static void PlayOut(RunState run, FightOutcome outcome)
        {
            for (int step = 0; step < 400 && run.Phase != RunPhase.Over; step++)
            {
                switch (run.Phase)
                {
                    case RunPhase.ChooseStop:
                        run.MoveTo(run.Choices[0]);
                        break;
                    case RunPhase.Prep:
                        run.ResolveFight(outcome);
                        break;
                    case RunPhase.EliteReward:
                        run.SkipReward();
                        break;
                    case RunPhase.Merchant:
                        run.LeaveMerchant();
                        break;
                    case RunPhase.Camp:
                        run.CampTrain();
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
                    return;
                }
            }

            Assert.Fail("an event had no choice to take");
        }
    }
}
