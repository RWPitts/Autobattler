using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Wounds: units that fall in a win or a draw come back Wounded, a fight heals the wound of every unit that fought, and a heart heals a Wounded unit in prep.</summary>
    public class RunWoundTests
    {
        private static RunState AtFirstFight(int hearts = RunRules.STARTING_HEARTS)
        {
            RunContent content = RunTestContent.Create(QuietEvent());
            RunState run = WithHearts(RunState.Start(content, 1), content, hearts);
            Assert.That(run.MoveTo(run.Choices[0]), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            return run;
        }

        [TestCase(FightOutcome.Win)]
        [TestCase(FightOutcome.Draw)]
        public void UnitsThatFellInAWinOrADrawAreWoundedAndStayOnTheBoard(FightOutcome outcome)
        {
            RunState run = AtFirstFight();
            OwnedUnit fell = PlaceUnit(run, BoardSlot(0));
            OwnedUnit alsoFell = PlaceUnit(run, BoardSlot(1));
            OwnedUnit survived = PlaceUnit(run, BoardSlot(2));

            Assert.That(run.ResolveFight(outcome, new[] { BoardSlot(0), BoardSlot(1) }), Is.EqualTo(RunResult.Ok));

            Assert.That(fell.IsWounded, Is.True);
            Assert.That(alsoFell.IsWounded, Is.True);
            Assert.That(survived.IsWounded, Is.False);
            Assert.That(run.Prep.Roster.Get(BoardSlot(0)), Is.SameAs(fell));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop), "no Fallen step after a win or a draw");
            Assert.That(run.Fallen, Is.Empty);
        }

        [TestCase(FightOutcome.Win, 3)]
        [TestCase(FightOutcome.Draw, 2)]
        public void EveryUnitOfTheBoardGetsTheFightsXpIncludingTheWoundedOnes(FightOutcome outcome, int xp)
        {
            RunState run = AtFirstFight();
            OwnedUnit fell = PlaceUnit(run, BoardSlot(0));
            OwnedUnit survived = PlaceUnit(run, BoardSlot(1));
            OwnedUnit onBench = PlaceUnit(run, Slot.Bench(0));

            run.ResolveFight(outcome, new[] { BoardSlot(0) });

            Assert.That(fell.TotalXp, Is.EqualTo(xp));
            Assert.That(survived.TotalXp, Is.EqualTo(xp));
            Assert.That(onBench.TotalXp, Is.EqualTo(0), "the bench does not fight");
        }

        [Test]
        public void AUnitThatFoughtWoundedIsHealedByTheFight()
        {
            RunState run = AtFirstFight();
            OwnedUnit unit = PlaceUnit(run, BoardSlot(0));
            unit.Wound();

            run.ResolveFight(FightOutcome.Win);

            Assert.That(unit.IsWounded, Is.False);
        }

        [Test]
        public void AUnitThatFoughtWoundedAndFellAgainIsWoundedAgain()
        {
            RunState run = AtFirstFight();
            OwnedUnit unit = PlaceUnit(run, BoardSlot(0));
            unit.Wound();

            run.ResolveFight(FightOutcome.Win, new[] { BoardSlot(0) });

            Assert.That(unit.IsWounded, Is.True);
        }

        [Test]
        public void AWoundedUnitOnTheBenchStaysWoundedThroughAFight()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(0));
            OwnedUnit benched = PlaceUnit(run, Slot.Bench(0));
            benched.Wound();

            run.ResolveFight(FightOutcome.Win);

            Assert.That(benched.IsWounded, Is.True);
        }

        [Test]
        public void ALossHealsTheWoundOfTheSurvivorsToo()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(0));
            OwnedUnit survivor = PlaceUnit(run, BoardSlot(1));
            survivor.Wound();

            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) });

            Assert.That(survivor.IsWounded, Is.False);
        }

        [Test]
        public void BadFallenSlotsAreRefusedAndNothingChanges()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, Slot.Bench(0));
            string before = Json(run);

            Assert.That(run.ResolveFight(FightOutcome.Win, new[] { Slot.Bench(0) }), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.ResolveFight(FightOutcome.Win, new[] { BoardSlot(4) }), Is.EqualTo(RunResult.EmptySlot));
            Assert.That(run.ResolveFight(FightOutcome.Win, new[] { BoardSlot(0), BoardSlot(0) }), Is.EqualTo(RunResult.InvalidIndex));

            Assert.That(Json(run), Is.EqualTo(before));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void HealingAWoundedUnitCostsOneHeartAndClearsTheWound(bool onBench)
        {
            RunState run = AtFirstFight();
            Slot slot = onBench ? Slot.Bench(2) : BoardSlot(1);
            OwnedUnit unit = PlaceUnit(run, slot);
            unit.Wound();
            int version = run.Prep.Version;

            Assert.That(run.CheckHeal(slot), Is.EqualTo(RunResult.Ok));
            Assert.That(run.HealUnit(slot), Is.EqualTo(RunResult.Ok));

            Assert.That(unit.IsWounded, Is.False);
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - RunRules.HEAL_COST));
            Assert.That(run.Prep.Version, Is.GreaterThan(version), "the prep screen redraws");
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
        }

        [Test]
        public void ACheckChangesNothing()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(0)).Wound();
            string before = Json(run);

            run.CheckHeal(BoardSlot(0));
            run.CheckHeal(BoardSlot(3));

            Assert.That(Json(run), Is.EqualTo(before));
        }

        [Test]
        public void ANeedlessOrImpossibleHealIsRefusedAndCostsNothing()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(0));
            string before = Json(run);

            Assert.That(run.HealUnit(BoardSlot(0)), Is.EqualTo(RunResult.NotWounded));
            Assert.That(run.HealUnit(BoardSlot(3)), Is.EqualTo(RunResult.EmptySlot));

            Assert.That(Json(run), Is.EqualTo(before));
        }

        [Test]
        public void HealingNeedsAHeart()
        {
            RunState run = AtFirstFight(0);
            OwnedUnit unit = PlaceUnit(run, BoardSlot(0));
            unit.Wound();

            Assert.That(run.CheckHeal(BoardSlot(0)), Is.EqualTo(RunResult.NotEnoughHearts));
            Assert.That(run.HealUnit(BoardSlot(0)), Is.EqualTo(RunResult.NotEnoughHearts));

            Assert.That(unit.IsWounded, Is.True);
            Assert.That(run.Hearts, Is.EqualTo(0));
        }

        [Test]
        public void HealingIsOnlyForPrep()
        {
            RunState run = AtFirstFight();
            OwnedUnit unit = PlaceUnit(run, BoardSlot(0));
            unit.Wound();
            run.ResolveFight(FightOutcome.Win, new[] { BoardSlot(0) });
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));

            Assert.That(run.CheckHeal(BoardSlot(0)), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.HealUnit(BoardSlot(0)), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(unit.IsWounded, Is.True);
        }

        [Test]
        public void ATrainedWoundedUnitStaysWounded()
        {
            RunState run = AtFirstFight();
            OwnedUnit target = PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, Slot.Bench(0));
            target.Wound();

            Assert.That(run.Prep.TrainUnit(Slot.Bench(0), BoardSlot(0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(target.IsWounded, Is.True);
        }
    }
}
