using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>The run remembers the stops it walked, in order, and a save keeps them; a saved path that could not have been walked is refused.</summary>
    public class RunPathTests
    {
        private static readonly RunContent Content = RunTestContent.Create();

        private static RunState RunAfterMoves(int moves)
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 7);
            for (int i = 0; i < moves; i++)
            {
                ReturnToMap(run);
                Assert.That(run.MoveTo(run.Choices[run.Choices.Count - 1]), Is.EqualTo(RunResult.Ok));
            }

            ReturnToMap(run);
            return run;
        }

        private static void AssertRefused(RunSaveData data)
        {
            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }

        [Test]
        public void ThePathGrowsOnEveryMoveAndEndsOnTheCurrentStop()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 7);
            Assert.That(run.Path, Is.Empty);

            var walked = new List<StopId>();
            for (int i = 0; i < 4; i++)
            {
                ReturnToMap(run);
                StopId next = run.Choices[0];
                run.MoveTo(next);
                walked.Add(next);

                Assert.That(run.Path, Is.EqualTo(walked));
                Assert.That(run.Path[run.Path.Count - 1], Is.EqualTo(run.Position.Value));
            }
        }

        [Test]
        public void SavingAndLoadingKeepsThePath()
        {
            RunState run = RunAfterMoves(3);

            RunState loaded = LoadFromJson(Content, Json(run));

            Assert.That(loaded.Path, Is.EqualTo(run.Path));
            Assert.That(loaded.Path.Count, Is.EqualTo(3));
        }

        [Test]
        public void AFreshRunSavesAnEmptyPath()
        {
            RunSaveData data = RunTestPlay.StartWithoutLeader(Content, 7).Save();

            Assert.That(data.pathFloors, Is.Empty);
            Assert.That(data.pathIndices, Is.Empty);
            Assert.That(RunState.Load(Content, data).Path, Is.Empty);
        }

        [Test]
        public void APathWithoutItsArraysOrWithArraysOfDifferentLengthsIsRefused()
        {
            RunSaveData noFloors = RunAfterMoves(3).Save();
            noFloors.pathFloors = null;
            AssertRefused(noFloors);

            RunSaveData shortIndices = RunAfterMoves(3).Save();
            shortIndices.pathIndices = shortIndices.pathIndices.Take(2).ToArray();
            AssertRefused(shortIndices);
        }

        [Test]
        public void APathThatDoesNotFitThePositionIsRefused()
        {
            RunSaveData pathWithoutPosition = RunAfterMoves(3).Save();
            pathWithoutPosition.positionFloor = 0;
            pathWithoutPosition.positionIndex = 0;
            AssertRefused(pathWithoutPosition);

            RunSaveData positionWithoutPath = RunAfterMoves(3).Save();
            positionWithoutPath.pathFloors = new int[0];
            positionWithoutPath.pathIndices = new int[0];
            AssertRefused(positionWithoutPath);

            RunSaveData fresh = RunTestPlay.StartWithoutLeader(Content, 7).Save();
            fresh.pathFloors = new[] { 1 };
            fresh.pathIndices = new[] { 0 };
            AssertRefused(fresh);
        }

        [Test]
        public void APathThatDoesNotStartOnFloorOneIsRefused()
        {
            RunSaveData data = RunAfterMoves(3).Save();
            data.pathFloors = data.pathFloors.Skip(1).ToArray();
            data.pathIndices = data.pathIndices.Skip(1).ToArray();

            AssertRefused(data);
        }

        [Test]
        public void APathWithAStepThatIsNotLinkedFromTheOneBeforeIsRefused()
        {
            RunSaveData data = RunAfterMoves(3).Save();
            data.pathFloors[1] = data.pathFloors[2];
            data.pathIndices[1] = data.pathIndices[2];

            AssertRefused(data);
        }

        [Test]
        public void APathThatDoesNotEndOnThePositionIsRefused()
        {
            RunSaveData data = RunAfterMoves(3).Save();
            data.pathFloors = data.pathFloors.Take(2).ToArray();
            data.pathIndices = data.pathIndices.Take(2).ToArray();

            AssertRefused(data);
        }

        [Test]
        public void TheUnchangedSaveOfAWalkedRunLoads()
        {
            RunSaveData data = RunAfterMoves(3).Save();

            Assert.That(() => RunState.Load(Content, data), Throws.Nothing);
        }
    }
}
