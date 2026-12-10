using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Gear across the run: a fallen unit's gear, the camp's Forge, and slots, gear and the Armory in a save.</summary>
    public class GearRunTests
    {
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());
        private static readonly OwnedGear Blade = new OwnedGear(RunTestContent.BLADE);
        private static readonly OwnedGear MasterBlade = new OwnedGear(RunTestContent.BLADE, true);
        private static readonly OwnedGear Charm = new OwnedGear(RunTestContent.CHARM);

        private static RunState Reload(RunState run)
        {
            return LoadFromJson(Content, Json(run));
        }

        private static RunState AtCamp()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            GoTo(run, StopType.Camp);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
            return run;
        }

        /// <summary>A rank 10 unit wearing the blade and a rank 2 unit with 2 slots wearing the charm fell (3 hearts) with 2 hearts left.</summary>
        private static RunState OnTheFallenStep()
        {
            RunState run = WithHearts(RunTestPlay.StartWithoutLeader(Content, 1), Content, 2);
            run.MoveTo(run.Choices[0]);
            PlaceUnit(run, BoardSlot(0), 10).Wear(Blade);
            OwnedUnit kept = PlaceUnit(run, BoardSlot(1), 2);
            kept.AddSlot();
            kept.Wear(Charm);
            PlaceUnit(run, BoardSlot(2), 1);
            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0), BoardSlot(1) });
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            return run;
        }

        [Test]
        public void AUnitLetGoLeavesItsGearInTheArmoryAndOneBroughtBackKeepsItsSlotsAndGear()
        {
            RunState run = OnTheFallenStep();
            Assert.That(run.LetGo(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.BringBack(1), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Prep.Armory.Pieces, Is.Empty, "the gear stays on the unit until the step is confirmed");

            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { Blade }));
            OwnedUnit back = run.Prep.Roster.Get(BoardSlot(1));
            Assert.That(back.Slots, Is.EqualTo(2));
            Assert.That(back.Gear, Is.EqualTo(new[] { Charm }));
        }

        [Test]
        public void AFallenUnitKeepsItsGearThroughASave()
        {
            RunState loaded = Reload(OnTheFallenStep());

            Assert.That(loaded.Fallen[0].Unit.Gear, Is.EqualTo(new[] { Blade }));
            Assert.That(loaded.Fallen[1].Unit.Slots, Is.EqualTo(2));
            Assert.That(loaded.Fallen[1].Unit.Gear, Is.EqualTo(new[] { Charm }));
        }

        [Test]
        public void TheForgeAddsASlotAndEndsTheCamp()
        {
            RunState run = AtCamp();
            OwnedUnit unit = PlaceUnit(run, Slot.Bench(0));
            Assert.That(run.ForgeChoices(), Is.EqualTo(new[] { Slot.Bench(0) }));

            Assert.That(run.CampForge(Slot.Bench(0)), Is.EqualTo(RunResult.Ok));

            Assert.That(unit.Slots, Is.EqualTo(2));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void TheForgeStopsAtTheMostSlots()
        {
            RunState run = AtCamp();
            OwnedUnit full = PlaceUnit(run, Slot.Bench(0));
            full.AddSlot();
            full.AddSlot();
            PlaceUnit(run, BoardSlot(3));
            Assert.That(full.Slots, Is.EqualTo(RunRules.MAX_SLOTS));

            Assert.That(run.ForgeChoices(), Is.EqualTo(new[] { BoardSlot(3) }));
            Assert.That(run.CampForge(Slot.Bench(0)), Is.EqualTo(RunResult.InvalidChoice));
            Assert.That(run.CampForge(Slot.Bench(1)), Is.EqualTo(RunResult.EmptySlot));
            Assert.That(run.CampForge(Slot.Bench(RunRules.BENCH_SLOTS)), Is.EqualTo(RunResult.InvalidChoice));

            Assert.That(full.Slots, Is.EqualTo(RunRules.MAX_SLOTS));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
        }

        [Test]
        public void TheForgeOnlyWorksAtACamp()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            OwnedUnit unit = PlaceUnit(run, Slot.Bench(0));

            Assert.That(run.CampForge(Slot.Bench(0)), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(unit.Slots, Is.EqualTo(RunRules.START_SLOTS));
        }

        [Test]
        public void SlotsGearAndTheArmoryComeBackFromASave()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            OwnedUnit unit = PlaceUnit(run, BoardSlot(2, 1));
            unit.AddSlot();
            unit.AddSlot();
            unit.Wear(MasterBlade);
            unit.Wear(Charm);
            run.Prep.AddGear(Blade);
            run.Prep.AddGear(MasterBlade);

            RunState loaded = Reload(run);

            OwnedUnit restored = loaded.Prep.Roster.Get(BoardSlot(2, 1));
            Assert.That(restored.Slots, Is.EqualTo(3));
            Assert.That(restored.Gear, Is.EqualTo(new[] { MasterBlade, Charm }));
            Assert.That(loaded.Prep.Armory.Pieces, Is.EqualTo(new[] { Blade, MasterBlade }));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [Test]
        public void ASaveWithGearTheCatalogDoesNotKnowIsRefused()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            PlaceUnit(run, Slot.Bench(0));
            RunSaveData data = run.Save();
            data.prep.armoryIds = new[] { "gear.test.unknown" };
            data.prep.armoryMasterwork = new[] { false };
            data.prep.armorySecondIds = new[] { string.Empty };

            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));

            data = run.Save();
            data.prep.units[0].gearIds = new[] { RunTestContent.CHARM };
            data.prep.units[0].gearMasterwork = new[] { true };
            data.prep.units[0].gearSecondIds = new[] { string.Empty };
            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }

        [Test]
        public void ASaveWithMoreGearThanSlotsOrImpossibleSlotsIsRefused()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            PlaceUnit(run, Slot.Bench(0));
            RunSaveData data = run.Save();
            data.prep.units[0].gearIds = new[] { RunTestContent.BLADE, RunTestContent.CHARM };
            data.prep.units[0].gearMasterwork = new[] { false, false };
            data.prep.units[0].gearSecondIds = new[] { string.Empty, string.Empty };
            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));

            foreach (int slots in new[] { 0, RunRules.MAX_SLOTS + 1 })
            {
                data = run.Save();
                data.prep.units[0].slots = slots;
                Assert.Throws<RunSaveException>(() => RunState.Load(Content, data), slots + " slots");
            }

            data = run.Save();
            data.prep.armoryIds = new[] { RunTestContent.BLADE };
            data.prep.armoryMasterwork = new bool[0];
            data.prep.armorySecondIds = new[] { string.Empty };
            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data), "the arrays must match");
        }
    }
}
