using System;
using System.IO;
using Autobattler.Run;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks the save file of a run in a scratch folder. These tests never touch the real save folder under the persistent data path.</summary>
    public class RunSaveStoreTests
    {
        private string folder;
        private RunSaveStore store;
        private RunContent content;

        [SetUp]
        public void MakeScratchFolder()
        {
            folder = Path.Combine(Path.GetTempPath(), "autobattler-tests-" + Guid.NewGuid().ToString("N"));
            store = new RunSaveStore(folder);
            content = AssetDatabase.LoadAssetAtPath<RunContentAsset>("Assets/Data/Run/Temp_RunContent.asset").BuildContent();
        }

        [TearDown]
        public void RemoveScratchFolder()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void ASaveRoundTripsThroughJsonUtility()
        {
            RunSaveData data = RunState.Start(content, 12345).Save();

            store.Write(data);

            Assert.IsTrue(store.TryRead(out RunSaveData read, out string problem), problem);
            Assert.AreEqual(JsonUtility.ToJson(data), JsonUtility.ToJson(read));
        }

        [Test]
        public void ARoundTrippedSaveLoadsToTheSameRun()
        {
            RunState run = RunLeaderTestSupport.ChoosePlainLeader(RunState.Start(content, 777));
            run.MoveTo(run.Choices[0]);
            store.Write(run.Save());

            store.TryRead(out RunSaveData read, out string _);
            RunState loaded = RunState.Load(content, read);

            Assert.AreEqual(JsonUtility.ToJson(run.Save()), JsonUtility.ToJson(loaded.Save()));
        }

        [Test]
        public void WithoutAFileThereIsNothingToRead()
        {
            Assert.IsFalse(store.Exists);
            Assert.IsFalse(store.TryRead(out RunSaveData data, out string problem));
            Assert.IsNull(data);
            Assert.IsNotEmpty(problem);
        }

        [Test]
        public void AnOlderSaveIsReplacedAndNoTemporaryFileIsLeft()
        {
            store.Write(RunState.Start(content, 1).Save());
            RunSaveData newer = RunState.Start(content, 2).Save();

            store.Write(newer);

            store.TryRead(out RunSaveData read, out string _);
            Assert.AreEqual(2, read.seed);
            Assert.AreEqual(1, Directory.GetFiles(folder).Length);
        }

        [Test]
        public void DeleteRemovesTheFileAndIsHarmlessWithoutOne()
        {
            store.Delete();
            store.Write(RunState.Start(content, 1).Save());

            store.Delete();

            Assert.IsFalse(store.Exists);
        }

        [Test]
        public void AGarbageFileCannotBeRead()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(store.FilePath, "this is not json {{{");

            Assert.IsFalse(store.TryRead(out RunSaveData _, out string problem));
            Assert.IsNotEmpty(problem);
        }

        [Test]
        public void AnEmptyFileCannotBeRead()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(store.FilePath, string.Empty);

            Assert.IsFalse(store.TryRead(out RunSaveData _, out string problem));
            Assert.IsNotEmpty(problem);
        }

        [Test]
        public void TheScratchStoreStaysInsideItsFolder()
        {
            StringAssert.StartsWith(folder, store.FilePath);
            Assert.IsFalse(store.FilePath.StartsWith(Application.persistentDataPath, StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void ThePlayersStoreIsInASavesFolderUnderThePersistentDataPath()
        {
            string path = RunSaveStore.ForPlayer().FilePath;

            StringAssert.StartsWith(Application.persistentDataPath.Replace('\\', '/'), path.Replace('\\', '/'));
            StringAssert.Contains("saves", path);
            StringAssert.EndsWith("run.json", path);
        }

        [Test]
        public void AStoreNeedsAFolder()
        {
            Assert.Throws<ArgumentException>(() => new RunSaveStore(string.Empty));
        }
    }
}
