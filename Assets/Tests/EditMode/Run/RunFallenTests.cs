using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>The loss: units that fell die, the Fallen step lets the player bring each back for hearts or let it go, and the run ends when nobody is left.</summary>
    public class RunFallenTests
    {
        private static RunState AtFirstFight(int hearts = RunRules.STARTING_HEARTS)
        {
            RunContent content = RunTestContent.Create(QuietEvent());
            RunState run = WithHearts(RunState.Start(content, 1), content, hearts);
            Assert.That(run.MoveTo(run.Choices[0]), Is.EqualTo(RunResult.Ok));
            return run;
        }

        /// <summary>A first fight with units of the given ranks on board cells 0, 1, 2 ...; the first ones fall in a loss.</summary>
        private static RunState LostWithFallen(int fallenCount, int hearts = RunRules.STARTING_HEARTS, params int[] ranks)
        {
            RunState run = AtFirstFight(hearts);
            var fallen = new List<Slot>();
            for (int i = 0; i < ranks.Length; i++)
            {
                PlaceUnit(run, BoardSlot(i), ranks[i]);
                if (i < fallenCount)
                {
                    fallen.Add(BoardSlot(i));
                }
            }

            Assert.That(run.ResolveFight(FightOutcome.Loss, fallen), Is.EqualTo(RunResult.Ok));
            return run;
        }

        [Test]
        public void ALossTakesTheFallenOffTheBoardAndWaitsOnTheFallenStep()
        {
            RunContent content = RunTestContent.Create(QuietEvent());
            RunState run = RunState.Start(content, 1);
            run.MoveTo(run.Choices[0]);
            PlaceUnit(run, BoardSlot(0), 1);
            PlaceUnit(run, BoardSlot(1), 4);
            OwnedUnit survivor = PlaceUnit(run, BoardSlot(2), 7);
            int gold = run.Prep.Gold;
            int hearts = run.Hearts;
            int survivorXp = survivor.TotalXp;

            Assert.That(run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0), BoardSlot(1) }), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            Assert.That(run.Fallen.Count, Is.EqualTo(2));
            Assert.That(run.Fallen[0].Slot, Is.EqualTo(BoardSlot(0)));
            Assert.That(run.Fallen[1].Cost, Is.EqualTo(2), "rank 4 costs 2 hearts");
            Assert.That(run.Prep.Roster.Get(BoardSlot(0)), Is.Null);
            Assert.That(run.Prep.Roster.Get(BoardSlot(2)), Is.SameAs(survivor));
            Assert.That(run.Hearts, Is.EqualTo(hearts), "a loss costs no hearts by itself");
            Assert.That(run.Prep.Gold - gold, Is.EqualTo(RunRules.FightGold(1, FightOutcome.Loss)), "income without the win bonus");
            Assert.That(survivor.TotalXp - survivorXp, Is.EqualTo(RunRules.FIGHT_UNIT_XP), "the survivor got the fight's XP");
            Assert.That(run.CurrentGroup, Is.Not.Null, "the fight's group is still known");
            Assert.That(run.Choices, Is.Empty);
        }

        [TestCase(1, 1)]
        [TestCase(3, 1)]
        [TestCase(4, 2)]
        [TestCase(6, 2)]
        [TestCase(7, 3)]
        [TestCase(9, 3)]
        public void BringingAUnitBackCostsHeartsByRank(int rank, int cost)
        {
            RunState run = LostWithFallen(1, RunRules.STARTING_HEARTS, rank);

            Assert.That(RunRules.BringBackCost(rank), Is.EqualTo(cost));
            Assert.That(run.Fallen[0].Cost, Is.EqualTo(cost));
            Assert.That(run.CheckBringBack(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.BringBack(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - cost));
            Assert.That(run.Fallen[0].Choice, Is.EqualTo(FallenChoice.BringBack));
        }

        [Test]
        public void AUnitBroughtBackAfterTheFirstLossReturnsHealthyWithTheFightsXp()
        {
            RunState run = LostWithFallen(2, RunRules.STARTING_HEARTS, 1, 2, 3);
            OwnedUnit unit = run.Fallen[0].Unit;
            int xpBefore = unit.TotalXp;
            run.BringBack(0);
            run.LetGo(1);

            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Roster.Get(BoardSlot(0)), Is.SameAs(unit));
            Assert.That(unit.IsWounded, Is.False);
            Assert.That(unit.TotalXp - xpBefore, Is.EqualTo(RunRules.FIGHT_UNIT_XP));
            Assert.That(run.Prep.Roster.Get(BoardSlot(1)), Is.Null, "the unit let go is gone");
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.Fallen, Is.Empty);
        }

        [Test]
        public void AUnitBroughtBackAfterLaterLossesReturnsWounded()
        {
            RunState run = LostWithFallen(1, RunRules.STARTING_HEARTS, 1, 1);
            run.BringBack(0);
            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Prep.Roster.Get(BoardSlot(0)).IsWounded, Is.False);

            Assert.That(run.MoveTo(run.Choices[0]), Is.EqualTo(RunResult.Ok));
            Assert.That(run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) }), Is.EqualTo(RunResult.Ok));
            run.BringBack(0);
            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Roster.Get(BoardSlot(0)).IsWounded, Is.True);
        }

        [Test]
        public void AUnitLetGoGetsNoXpAndCostsNothing()
        {
            RunState run = LostWithFallen(1, RunRules.STARTING_HEARTS, 1, 1);
            OwnedUnit unit = run.Fallen[0].Unit;

            Assert.That(run.LetGo(0), Is.EqualTo(RunResult.Ok));
            run.ConfirmFallen();

            Assert.That(unit.TotalXp, Is.EqualTo(0));
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));
            Assert.That(run.Prep.Roster.Get(BoardSlot(0)), Is.Null);
        }

        [Test]
        public void TheFallenStepCannotBeConfirmedWhileAUnitIsUndecided()
        {
            RunState run = LostWithFallen(2, RunRules.STARTING_HEARTS, 1, 1, 1);
            run.LetGo(0);

            Assert.That(run.CheckConfirmFallen(), Is.EqualTo(RunResult.FallenUndecided));
            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.FallenUndecided));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));

            run.BringBack(1);

            Assert.That(run.CheckConfirmFallen(), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void ChoicesCanChangeUntilTheStepIsConfirmedAndHeartsFollow()
        {
            RunState run = LostWithFallen(1, RunRules.STARTING_HEARTS, 4, 1);

            run.BringBack(0);
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - 2));
            run.BringBack(0);
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - 2), "choosing it twice pays once");

            run.LetGo(0);
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS), "letting it go refunds the hearts");
            Assert.That(run.Fallen[0].Choice, Is.EqualTo(FallenChoice.LetGo));
            run.LetGo(0);
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));

            run.BringBack(0);
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - 2));
            Assert.That(run.Fallen[0].Choice, Is.EqualTo(FallenChoice.BringBack));
        }

        [Test]
        public void ABringBackThePlayerCannotAffordIsRefusedAndChangesNothing()
        {
            RunState run = LostWithFallen(2, 1, 4, 1, 1);
            string before = Json(run);

            Assert.That(run.CheckBringBack(0), Is.EqualTo(RunResult.NotEnoughHearts));
            Assert.That(run.BringBack(0), Is.EqualTo(RunResult.NotEnoughHearts));
            Assert.That(Json(run), Is.EqualTo(before));

            Assert.That(run.BringBack(1), Is.EqualTo(RunResult.Ok), "a rank 1 unit costs 1 heart");
            Assert.That(run.Hearts, Is.EqualTo(0));
            Assert.That(run.BringBack(0), Is.EqualTo(RunResult.NotEnoughHearts));
        }

        [Test]
        public void ABadFallenIndexOrPhaseIsRefused()
        {
            RunState run = LostWithFallen(1, RunRules.STARTING_HEARTS, 1, 1);

            Assert.That(run.CheckBringBack(-1), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.BringBack(1), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.LetGo(5), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(NewRun().BringBack(0), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(NewRun().LetGo(0), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(NewRun().ConfirmFallen(), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void RunningOutOfHeartsNeverEndsTheRun()
        {
            RunState run = LostWithFallen(1, 0, 3, 1);

            Assert.That(run.Hearts, Is.EqualTo(0));
            Assert.That(run.BringBack(0), Is.EqualTo(RunResult.NotEnoughHearts));
            run.LetGo(0);
            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.Hearts, Is.EqualTo(0));
        }

        [Test]
        public void TheRunEndsWhenNoUnitIsLeftOnTheBoardOrTheBench()
        {
            RunState run = LostWithFallen(2, RunRules.STARTING_HEARTS, 1, 1);
            run.LetGo(0);
            run.LetGo(1);

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress), "not before the step is confirmed");
            run.ConfirmFallen();

            Assert.That(run.Status, Is.EqualTo(RunStatus.Lost));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Over));
            Assert.That(run.Fallen, Is.Empty);
        }

        [Test]
        public void AUnitOnTheBenchKeepsTheRunGoing()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, Slot.Bench(3));
            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) });
            run.LetGo(0);

            run.ConfirmFallen();

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void AUnitBroughtBackKeepsTheRunGoing()
        {
            RunState run = LostWithFallen(1, RunRules.STARTING_HEARTS, 1);
            run.BringBack(0);

            run.ConfirmFallen();

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Prep.Roster.BoardCount, Is.EqualTo(1));
        }

        [Test]
        public void ALossToTheBossWithDeadUnitsGoesThroughTheFallenStepThenBackToTheBossPrep()
        {
            RunContent content = RunTestContent.Create(QuietEvent());
            RunState run = RunState.Start(content, 4);
            GoToBoss(run);
            PlaceUnit(run, BoardSlot(0), 2);
            PlaceUnit(run, BoardSlot(1), 2);
            int gold = run.Prep.Gold;

            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) });

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold), "the boss pays nothing for a loss");
            run.BringBack(0);
            run.ConfirmFallen();
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            Assert.That(run.CurrentStop.Type, Is.EqualTo(StopType.Boss));
            Assert.That(run.Prep.Roster.Get(BoardSlot(0)).IsWounded, Is.False);
        }

        [Test]
        public void ADrawAtTheBossCountsAsALossForTheUnitsThatFell()
        {
            RunState run = NewRun(4, QuietEvent());
            GoToBoss(run);
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, BoardSlot(1));

            run.ResolveFight(FightOutcome.Draw, new[] { BoardSlot(1) });

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            Assert.That(run.Prep.Roster.Get(BoardSlot(1)), Is.Null, "the unit died, it was not Wounded");
            Assert.That((run.FightsDrawn, run.FightsLost), Is.EqualTo((1, 0)), "still recorded as a draw");
        }

        [Test]
        public void AFallenStepAfterABossDrawIsTheFirstOneEvenAfterASave()
        {
            RunContent content = RunTestContent.Create(QuietEvent());
            RunState run = RunState.Start(content, 4);
            GoToBoss(run);
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, BoardSlot(1));
            run.ResolveFight(FightOutcome.Draw, new[] { BoardSlot(1) });
            run.BringBack(0);
            run.ConfirmFallen();
            Assert.That(run.Prep.Roster.Get(BoardSlot(1)).IsWounded, Is.False, "the boss draw's Fallen step is the first");

            RunState loaded = LoadFromJson(content, Json(run));
            loaded.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(1) });
            loaded.BringBack(0);
            loaded.ConfirmFallen();

            Assert.That(loaded.FightsLost, Is.EqualTo(1));
            Assert.That(loaded.Prep.Roster.Get(BoardSlot(1)).IsWounded, Is.True, "the first loss is the second Fallen step");
        }

        [Test]
        public void ADrawAtTheBossThatKilledNobodySkipsTheFallenStep()
        {
            RunState run = NewRun(4, QuietEvent());
            GoToBoss(run);
            PlaceUnit(run, BoardSlot(0));

            run.ResolveFight(FightOutcome.Draw);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
        }

        [Test]
        public void ALossAtAnEliteLeavesNoRewardAndTheFallenStepThenTheMap()
        {
            RunState run = NewRun(1, QuietEvent());
            GoTo(run, StopType.Elite);
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, BoardSlot(1));

            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) });
            run.LetGo(0);
            run.ConfirmFallen();

            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.Offers, Is.Empty);
        }

        [Test]
        public void SavePointsComeWhenTheFallenStepStartsAfterEachChoiceAndWhenItIsConfirmed()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, BoardSlot(1));
            int savePoints = 0;
            run.OnSavePoint += () => savePoints++;

            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) });
            Assert.That(savePoints, Is.EqualTo(1), "the Fallen step is saved, so quitting there resumes there");

            run.BringBack(0);
            Assert.That(savePoints, Is.EqualTo(2), "a choice is saved, so quitting there resumes with it");
            run.BringBack(0);
            Assert.That(savePoints, Is.EqualTo(2), "choosing the same again changes nothing");

            run.ConfirmFallen();
            Assert.That(savePoints, Is.EqualTo(3));
        }

        [Test]
        public void TheFallenStepEndingTheRunRaisesNoSavePoint()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(0));
            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) });
            run.LetGo(0);
            int savePoints = 0;
            run.OnSavePoint += () => savePoints++;

            run.ConfirmFallen();

            Assert.That(run.Status, Is.EqualTo(RunStatus.Lost));
            Assert.That(savePoints, Is.EqualTo(0));
        }

        [Test]
        public void TheFallenUnitsOfAFightAreFoundByUnitIdNotByTheirFinalCell()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(5, 2), 1, "Wizard3");
            PlaceUnit(run, BoardSlot(3, 0), 1, "Ranger2");
            PlaceUnit(run, BoardSlot(0, 1), 1, "Paladin1");
            var hp = new Dictionary<string, int> { { "Wizard3", 40 }, { "Ranger2", 1000000 }, { "Paladin1", 40 } };
            TeamSetup teamA = run.Prep.BuildTeam((id, form) => new UnitDefinition(id, hp[id], 1, attackRange: 1));
            var shooter = new UnitDefinition("Shooter", 1000000, 500, attackRange: 6);
            var teamB = new TeamSetup(new[]
            {
                new UnitPlacement(shooter, 1, new Cell(1, 5)),
                new UnitPlacement(shooter, 1, new Cell(4, 5)),
            });

            BattleResult result = BattleEngine.Simulate(7, teamA, teamB);
            List<Slot> fallen = FightFallen.SlotsOf(run.Prep.Roster, result);

            int dead = 0;
            foreach (UnitFinalState unit in result.Units)
            {
                if (unit.Team != Team.TeamA)
                {
                    continue;
                }

                dead += unit.IsAlive ? 0 : 1;
                Assert.That(fallen.Contains(Slot.Board(TeamBuilderCell(run, unit.Id))), Is.EqualTo(!unit.IsAlive), unit.Definition.Name);
                Assert.That(run.Prep.Roster.Get(Slot.Board(TeamBuilderCell(run, unit.Id))).Entry.Id, Is.EqualTo(unit.Definition.Name));
            }

            Assert.That(dead, Is.GreaterThan(0), "some unit fell");
            Assert.That(dead, Is.LessThan(3), "some unit survived");
            Assert.That(fallen.Count, Is.EqualTo(dead));
        }

        /// <summary>The board cell the unit with this id in the fight started on (row by row, as the team was built).</summary>
        private static Cell TeamBuilderCell(RunState run, int id)
        {
            var cells = new List<Cell>();
            for (int row = 0; row < SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    if (run.Prep.Roster.Get(BoardSlot(column, row)) != null)
                    {
                        cells.Add(new Cell(column, row));
                    }
                }
            }

            return cells[id];
        }
    }
}
