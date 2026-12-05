using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Party changes made on the map (gear, training, releasing) and <see cref="RunState.CommitPartyChanges"/>, which saves them.</summary>
    public class MapPartyTests
    {
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());
        private static readonly OwnedGear Blade = new OwnedGear(RunTestContent.BLADE);
        private static readonly OwnedGear Charm = new OwnedGear(RunTestContent.CHARM);

        private static RunState Reload(RunState run)
        {
            return LoadFromJson(Content, Json(run));
        }

        /// <summary>Commits on the map and checks the run said so: Ok, a save point, and a new version.</summary>
        private static void CommitOk(RunState run)
        {
            int saves = 0;
            int version = run.Version;
            run.OnSavePoint += () => saves++;

            Assert.That(run.CommitPartyChanges(), Is.EqualTo(RunResult.Ok));

            Assert.That(saves, Is.EqualTo(1));
            Assert.That(run.Version, Is.EqualTo(version + 1));
        }

        [Test]
        public void GearEquippedOnTheMapIsSaved()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            PlaceUnit(run, BoardSlot(1));
            run.Prep.AddGear(Blade);

            Assert.That(run.Prep.EquipGear(0, BoardSlot(1)), Is.EqualTo(PrepResult.Ok));
            CommitOk(run);

            RunState loaded = Reload(run);
            Assert.That(loaded.Prep.Roster.Get(BoardSlot(1)).Gear, Is.EqualTo(new[] { Blade }));
            Assert.That(loaded.Prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void GearMovedAndTakenOffOnTheMapIsSaved()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            PlaceUnit(run, BoardSlot(0)).Wear(Blade);
            PlaceUnit(run, Slot.Bench(0)).Wear(Charm);

            Assert.That(run.Prep.MoveGear(BoardSlot(0), 0, BoardSlot(2)), Is.Not.EqualTo(PrepResult.Ok), "an empty cell holds no unit");
            PlaceUnit(run, BoardSlot(2));
            Assert.That(run.Prep.MoveGear(BoardSlot(0), 0, BoardSlot(2)), Is.EqualTo(PrepResult.Ok));
            Assert.That(run.Prep.UnequipGear(Slot.Bench(0), 0), Is.EqualTo(PrepResult.Ok));
            CommitOk(run);

            RunState loaded = Reload(run);
            Assert.That(loaded.Prep.Roster.Get(BoardSlot(0)).Gear, Is.Empty);
            Assert.That(loaded.Prep.Roster.Get(BoardSlot(2)).Gear, Is.EqualTo(new[] { Blade }));
            Assert.That(loaded.Prep.Roster.Get(Slot.Bench(0)).Gear, Is.Empty);
            Assert.That(loaded.Prep.Armory.Pieces, Is.EqualTo(new[] { Charm }));
        }

        [Test]
        public void TrainingOnTheMapIsSaved()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            PlaceUnit(run, BoardSlot(1));
            PlaceUnit(run, Slot.Bench(0));
            int xpBefore = run.Prep.Roster.Get(BoardSlot(1)).TotalXp;

            Assert.That(run.Prep.TrainUnit(Slot.Bench(0), BoardSlot(1)), Is.EqualTo(PrepResult.Ok));
            CommitOk(run);

            RunState loaded = Reload(run);
            Assert.That(loaded.Prep.Roster.Get(Slot.Bench(0)), Is.Null);
            Assert.That(loaded.Prep.Roster.Get(BoardSlot(1)).TotalXp, Is.GreaterThan(xpBefore));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [Test]
        public void ReleasingOnTheMapGivesBackTheHeartCostAndIsSaved()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            PlaceUnit(run, BoardSlot(1), 3);
            int hearts = run.Hearts;

            Assert.That(run.Prep.ReleaseUnit(BoardSlot(1)), Is.EqualTo(PrepResult.Ok));
            Assert.That(run.Hearts, Is.EqualTo(hearts + RunRules.HeartCost(3)));
            CommitOk(run);

            RunState loaded = Reload(run);
            Assert.That(loaded.Prep.Roster.Get(BoardSlot(1)), Is.Null);
            Assert.That(loaded.Hearts, Is.EqualTo(hearts + RunRules.HeartCost(3)));
        }

        [Test]
        public void CommittingIsRefusedWithAStopOpen()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            GoTo(run, StopType.Camp);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
            AssertRefused(run);
        }

        [Test]
        public void CommittingIsRefusedInPrep()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            run.MoveTo(run.Choices[0]);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            AssertRefused(run);
        }

        private static void AssertRefused(RunState run)
        {
            int saves = 0;
            int version = run.Version;
            run.OnSavePoint += () => saves++;

            Assert.That(run.CommitPartyChanges(), Is.EqualTo(RunResult.WrongPhase));

            Assert.That(saves, Is.Zero);
            Assert.That(run.Version, Is.EqualTo(version));
        }
    }
}
