using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>The map's <see cref="PrepCommands"/>: every party change that goes through is saved with the run, a refused one is not, and nothing is saved outside the stop choice.</summary>
    public class MapCommandsTests
    {
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());
        private static readonly OwnedGear Blade = new OwnedGear(RunTestContent.BLADE);

        private RunState run;
        private PrepCommands commands;
        private int saves;
        private int version;

        [SetUp]
        public void SetUp()
        {
            run = RunTestPlay.StartWithoutLeader(Content, 1);
            commands = new PrepCommands(() => run.Prep, new Toast(new Label(), 1f), () => run.CommitPartyChanges());
            run.OnSavePoint += () => saves++;
        }

        private void StartCounting()
        {
            saves = 0;
            version = run.Version;
        }

        private void AssertSavedOnce()
        {
            Assert.That(saves, Is.EqualTo(1));
            Assert.That(run.Version, Is.GreaterThan(version));
        }

        [Test]
        public void EquippingSavesTheRun()
        {
            PlaceUnit(run, BoardSlot(1));
            run.Prep.AddGear(Blade);
            StartCounting();

            Assert.That(commands.EquipGear(0, BoardSlot(1), Vector2.zero), Is.EqualTo(PrepResult.Ok));

            AssertSavedOnce();
        }

        [Test]
        public void MovingAndTakingOffGearEachSaveTheRun()
        {
            PlaceUnit(run, BoardSlot(0)).Wear(Blade);
            PlaceUnit(run, Slot.Bench(0));
            StartCounting();

            Assert.That(commands.MoveGear(BoardSlot(0), 0, Slot.Bench(0), Vector2.zero), Is.EqualTo(PrepResult.Ok));
            AssertSavedOnce();

            StartCounting();
            Assert.That(commands.UnequipGear(Slot.Bench(0), 0, Vector2.zero), Is.EqualTo(PrepResult.Ok));
            AssertSavedOnce();
        }

        [Test]
        public void TrainingSavesTheRun()
        {
            PlaceUnit(run, BoardSlot(1));
            PlaceUnit(run, Slot.Bench(0));
            StartCounting();

            Assert.That(commands.Train(Slot.Bench(0), BoardSlot(1)), Is.EqualTo(PrepResult.Ok));

            AssertSavedOnce();
        }

        [Test]
        public void ReleasingSavesTheRun()
        {
            PlaceUnit(run, BoardSlot(1), 3);
            StartCounting();

            Assert.That(commands.Release(BoardSlot(1)), Is.EqualTo(PrepResult.Ok));

            AssertSavedOnce();
        }

        [Test]
        public void ARefusedChangeSavesNothing()
        {
            PlaceUnit(run, BoardSlot(1));
            StartCounting();

            Assert.That(commands.EquipGear(0, BoardSlot(1), Vector2.zero), Is.Not.EqualTo(PrepResult.Ok), "the Armory is empty");
            Assert.That(commands.Train(Slot.Bench(0), BoardSlot(1)), Is.Not.EqualTo(PrepResult.Ok), "the bench is empty");

            Assert.That(saves, Is.Zero);
            Assert.That(run.Version, Is.EqualTo(version));
        }

        [Test]
        public void NothingIsSavedWithAStopOpen()
        {
            GoTo(run, StopType.Camp);
            PlaceUnit(run, BoardSlot(1));
            run.Prep.AddGear(Blade);
            StartCounting();

            Assert.That(commands.EquipGear(0, BoardSlot(1), Vector2.zero), Is.EqualTo(PrepResult.Ok));

            Assert.That(saves, Is.Zero);
            Assert.That(run.Version, Is.EqualTo(version));
        }
    }
}
