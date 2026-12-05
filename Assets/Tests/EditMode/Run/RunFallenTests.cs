using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>
    /// Hearts and retries: every unit that falls costs its worth in hearts, paid at once when the hearts cover them all;
    /// otherwise the Fallen step lets the player choose whom to bring back. A loss is a try that gives nothing and is fought
    /// again; the run ends when nobody is left. Releasing a unit gives its hearts back.
    /// </summary>
    public class RunFallenTests
    {
        private static RunState AtFirstFight(int hearts = RunRules.STARTING_HEARTS)
        {
            RunContent content = RunTestContent.Create(QuietEvent());
            RunState run = WithHearts(RunTestPlay.StartWithoutLeader(content, 1), content, hearts);
            Assert.That(run.MoveTo(run.Choices[0]), Is.EqualTo(RunResult.Ok));
            return run;
        }

        /// <summary>Ends the fight with units of the given ranks on board cells 0, 1, 2 ...; the first <paramref name="fallenCount"/> of them fell.</summary>
        private static void Resolve(RunState run, FightOutcome outcome, int fallenCount, params int[] ranks)
        {
            var fallen = new List<Slot>();
            for (int i = 0; i < ranks.Length; i++)
            {
                PlaceUnit(run, BoardSlot(i), ranks[i]);
                if (i < fallenCount)
                {
                    fallen.Add(BoardSlot(i));
                }
            }

            Assert.That(run.ResolveFight(outcome, fallen), Is.EqualTo(RunResult.Ok));
        }

        /// <summary>A first fight lost with the hearts given, which may be too few for the units that fell.</summary>
        private static RunState LostWithFallen(int fallenCount, int hearts, params int[] ranks)
        {
            RunState run = AtFirstFight(hearts);
            Resolve(run, FightOutcome.Loss, fallenCount, ranks);
            return run;
        }

        [TestCase(1, 1)]
        [TestCase(3, 1)]
        [TestCase(4, 2)]
        [TestCase(6, 2)]
        [TestCase(7, 3)]
        [TestCase(9, 3)]
        public void AUnitIsWorthHeartsByRank(int rank, int cost)
        {
            Assert.That(RunRules.HeartCost(rank), Is.EqualTo(cost));
        }

        [TestCase(FightOutcome.Win, RunPhase.ChooseStop)]
        [TestCase(FightOutcome.Loss, RunPhase.Prep)]
        public void WhenTheHeartsCoverTheFallenTheyArePaidAtOnceAndEveryUnitStays(FightOutcome outcome, RunPhase next)
        {
            RunState run = AtFirstFight();

            Resolve(run, outcome, 2, 1, 4, 7);

            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - 1 - 2));
            Assert.That(run.Phase, Is.EqualTo(next));
            Assert.That(run.Fallen, Is.Empty);
            Assert.That(run.Prep.Roster.BoardCount, Is.EqualTo(3), "the fallen came back healthy to their slots");
        }

        [TestCase(StopType.Fight)]
        [TestCase(StopType.Elite)]
        [TestCase(StopType.Boss)]
        public void ALostTryGivesNothingAndTheSameStopIsFoughtAgain(StopType type)
        {
            RunState run = NewRun(4, QuietEvent());
            GoTo(run, type);
            StopId stop = run.CurrentStop.Id;
            OwnedUnit unit = PlaceUnit(run, BoardSlot(0));
            int gold = run.Prep.Gold;
            int partyXp = TotalXp(run.Prep.Party);
            int seed = run.FightSeed;
            int lost = run.FightsLost;

            Assert.That(run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) }, 5), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            Assert.That(run.CurrentStop.Id, Is.EqualTo(stop));
            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold), "no gold, not even what the Cutpurses stole");
            Assert.That(TotalXp(run.Prep.Party), Is.EqualTo(partyXp), "no party XP");
            Assert.That(unit.TotalXp, Is.EqualTo(0), "no unit XP");
            Assert.That(run.Prep.Dice.RollsLeft, Is.EqualTo(0), "no rolls for the retry");
            Assert.That(run.Offers, Is.Empty);
            Assert.That(run.FightsLost, Is.EqualTo(lost + 1));
            Assert.That(run.FightSeed, Is.Not.EqualTo(seed), "the retry is a new fight");
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - 1));
            Assert.That(run.Prep.Roster.Get(BoardSlot(0)), Is.SameAs(unit));
        }

        [Test]
        public void AWinPaysAndGivesTheFightsXpToEveryUnitThatFoughtTheFallenToo()
        {
            RunState run = AtFirstFight();
            OwnedUnit survivor = PlaceUnit(run, BoardSlot(0));
            OwnedUnit fell = PlaceUnit(run, BoardSlot(1));
            int gold = run.Prep.Gold;

            Assert.That(run.ResolveFight(FightOutcome.Win, new[] { BoardSlot(1) }), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold - gold, Is.EqualTo(RunRules.FightGold(1, FightOutcome.Win)));
            Assert.That(survivor.TotalXp, Is.EqualTo(RunRules.FIGHT_UNIT_XP + RunRules.WIN_UNIT_XP));
            Assert.That(fell.TotalXp, Is.EqualTo(RunRules.FIGHT_UNIT_XP + RunRules.WIN_UNIT_XP));
            Assert.That(run.Prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_ROLLS_PER_PREP));
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - 1));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void WhenTheHeartsFallShortEveryFallenUnitWaitsOnTheFallenStep()
        {
            RunState run = AtFirstFight(2);
            Resolve(run, FightOutcome.Loss, 2, 1, 4, 7);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            Assert.That(run.Fallen.Count, Is.EqualTo(2));
            Assert.That(run.Fallen[0].Slot, Is.EqualTo(BoardSlot(0)));
            Assert.That(run.Fallen[1].Cost, Is.EqualTo(2), "rank 4 costs 2 hearts");
            Assert.That(run.Prep.Roster.Get(BoardSlot(0)), Is.Null);
            Assert.That(run.Prep.Roster.Get(BoardSlot(1)), Is.Null);
            Assert.That(run.Prep.Roster.Get(BoardSlot(2)), Is.Not.Null);
            Assert.That(run.Hearts, Is.EqualTo(2), "nothing is paid before the player chooses");
            Assert.That(run.CurrentGroup, Is.Not.Null, "the fight's group is still known");
            Assert.That(run.Choices, Is.Empty);
        }

        [Test]
        public void AUnitThatCouldStillBeBroughtBackCannotBeLetGo()
        {
            RunState run = LostWithFallen(3, 2, 1, 1, 1);
            run.LetGo(0);
            run.LetGo(1);
            run.LetGo(2);

            Assert.That(run.CheckConfirmFallen(), Is.EqualTo(RunResult.MustBringBack));
            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.MustBringBack));
            run.BringBack(0);
            Assert.That(run.CheckConfirmFallen(), Is.EqualTo(RunResult.MustBringBack), "one heart is left for another");
            run.BringBack(1);

            Assert.That(run.Hearts, Is.EqualTo(0));
            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Prep.Roster.Get(BoardSlot(0)), Is.Not.Null);
            Assert.That(run.Prep.Roster.Get(BoardSlot(1)), Is.Not.Null);
            Assert.That(run.Prep.Roster.Get(BoardSlot(2)), Is.Null, "the unit let go is gone");
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep), "a loss is fought again");
        }

        [Test]
        public void AUnitTooDearToBringBackCanBeLetGo()
        {
            RunState run = LostWithFallen(2, 2, 7, 1);
            run.BringBack(1);
            run.LetGo(0);

            Assert.That(run.CheckConfirmFallen(), Is.EqualTo(RunResult.Ok), "3 hearts for the rank 7, only 1 left");
        }

        [Test]
        public void TheFallenStepCannotBeConfirmedWhileAUnitIsUndecided()
        {
            RunState run = LostWithFallen(2, 1, 1, 1);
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
            RunState run = LostWithFallen(2, 3, 4, 4);

            run.BringBack(0);
            Assert.That(run.Hearts, Is.EqualTo(1));
            run.BringBack(0);
            Assert.That(run.Hearts, Is.EqualTo(1), "choosing it twice pays once");

            run.LetGo(0);
            Assert.That(run.Hearts, Is.EqualTo(3), "letting it go refunds the hearts");
            Assert.That(run.Fallen[0].Choice, Is.EqualTo(FallenChoice.LetGo));
            run.LetGo(0);
            Assert.That(run.Hearts, Is.EqualTo(3));

            run.BringBack(0);
            Assert.That(run.Hearts, Is.EqualTo(1));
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
        public void UnitsBroughtBackAfterAWinReturnToTheirSlotsWithTheFightsXp()
        {
            RunState run = AtFirstFight(1);
            Resolve(run, FightOutcome.Win, 2, 1, 1, 1);
            OwnedUnit unit = run.Fallen[0].Unit;
            run.BringBack(0);
            run.LetGo(1);

            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Roster.Get(BoardSlot(0)), Is.SameAs(unit));
            Assert.That(unit.TotalXp, Is.EqualTo(RunRules.FIGHT_UNIT_XP + RunRules.WIN_UNIT_XP));
            Assert.That(run.Prep.Roster.Get(BoardSlot(1)), Is.Null);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop), "a win goes on to the map");
            Assert.That(run.Fallen, Is.Empty);
        }

        [Test]
        public void AnEliteWinShortOfHeartsOffersItsRewardAfterTheFallenStep()
        {
            RunContent content = RunTestContent.Create(QuietEvent());
            RunState run = RunTestPlay.StartWithoutLeader(content, 1);
            GoTo(run, StopType.Elite);
            run = WithHearts(run, content, 0);
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, BoardSlot(1));

            run.ResolveFight(FightOutcome.Win, new[] { BoardSlot(1) });
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            run.LetGo(0);
            run.ConfirmFallen();

            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            Assert.That(run.Offers.Count, Is.EqualTo(RunRules.OFFER_SIZE - RunRules.ELITE_FACE_OFFERS));
        }

        [Test]
        public void ABossWinShortOfHeartsWinsTheRunAfterTheFallenStep()
        {
            RunContent content = RunTestContent.Create(QuietEvent());
            RunState run = RunTestPlay.StartWithoutLeader(content, 4);
            GoToBoss(run);
            run = WithHearts(run, content, 0);
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, BoardSlot(1));

            run.ResolveFight(FightOutcome.Win, new[] { BoardSlot(1) });
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            run.LetGo(0);
            run.ConfirmFallen();

            Assert.That(run.Status, Is.EqualTo(RunStatus.Won));
        }

        [Test]
        public void RunningOutOfHeartsNeverEndsTheRun()
        {
            RunState run = LostWithFallen(1, 0, 3, 1);

            Assert.That(run.BringBack(0), Is.EqualTo(RunResult.NotEnoughHearts));
            run.LetGo(0);
            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            Assert.That(run.Hearts, Is.EqualTo(0));
        }

        [Test]
        public void TheRunEndsWhenNoUnitIsLeftOnTheBoardOrTheBench()
        {
            RunState run = LostWithFallen(2, 0, 1, 1);
            run.LetGo(0);
            run.LetGo(1);

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress), "not before the step is confirmed");
            run.ConfirmFallen();

            Assert.That(run.Status, Is.EqualTo(RunStatus.Lost));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Over));
            Assert.That(run.Fallen, Is.Empty);
        }

        [Test]
        public void ALossWithNoUnitAtAllEndsTheRunAtOnce()
        {
            RunState run = AtFirstFight();

            Assert.That(run.ResolveFight(FightOutcome.Loss), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Status, Is.EqualTo(RunStatus.Lost));
        }

        [Test]
        public void AUnitOnTheBenchKeepsTheRunGoing()
        {
            RunState run = AtFirstFight(0);
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, Slot.Bench(3));
            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) });
            run.LetGo(0);

            run.ConfirmFallen();

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
        }

        [Test]
        public void ABadFallenIndexOrPhaseIsRefused()
        {
            RunState run = LostWithFallen(1, 0, 1, 1);

            Assert.That(run.CheckBringBack(-1), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.BringBack(1), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.LetGo(5), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(NewRun().BringBack(0), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(NewRun().LetGo(0), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(NewRun().ConfirmFallen(), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void SavePointsComeWhenTheFallenStepStartsAfterEachChoiceAndWhenItIsConfirmed()
        {
            RunState run = AtFirstFight(1);
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, BoardSlot(1));
            int savePoints = 0;
            run.OnSavePoint += () => savePoints++;

            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0), BoardSlot(1) });
            Assert.That(savePoints, Is.EqualTo(1), "the Fallen step is saved, so quitting there resumes there");

            run.BringBack(0);
            Assert.That(savePoints, Is.EqualTo(2), "a choice is saved, so quitting there resumes with it");
            run.BringBack(0);
            Assert.That(savePoints, Is.EqualTo(2), "choosing the same again changes nothing");
            run.LetGo(1);
            Assert.That(savePoints, Is.EqualTo(3));

            run.ConfirmFallen();
            Assert.That(savePoints, Is.EqualTo(4));
        }

        [Test]
        public void TheFallenStepEndingTheRunRaisesNoSavePoint()
        {
            RunState run = AtFirstFight(0);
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

        [TestCase(1, 1)]
        [TestCase(4, 2)]
        [TestCase(7, 3)]
        public void ReleasingAUnitGivesItsHeartsBack(int rank, int hearts)
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, Slot.Bench(0), rank);
            int version = run.Version;

            Assert.That(run.Prep.ReleaseUnit(Slot.Bench(0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS + hearts));
            Assert.That(run.Version, Is.GreaterThan(version), "the screens hear of the new hearts");
        }

        [Test]
        public void AReleaseThatIsRefusedGivesNoHearts()
        {
            RunState run = AtFirstFight();

            Assert.That(run.Prep.ReleaseUnit(Slot.Bench(0)), Is.EqualTo(PrepResult.EmptySlot));

            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));
        }

        [Test]
        public void ReleasingWithoutARunStillWorks()
        {
            PrepState prep = RunTestSupport.NewPrep();
            RunTestSupport.RecruitUnit(prep, RunTestSupport.UnitId(prep, 0));

            Assert.That(prep.ReleaseUnit(Slot.Bench(0)), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Roster.Get(Slot.Bench(0)), Is.Null);
        }

        [Test]
        public void TheFallenUnitsOfAFightAreFoundByUnitIdNotByTheirFinalCell()
        {
            RunState run = AtFirstFight();
            PlaceUnit(run, BoardSlot(5, 2), 1, "Wizard3");
            PlaceUnit(run, BoardSlot(3, 0), 1, "Ranger2");
            PlaceUnit(run, BoardSlot(0, 1), 1, "Paladin1");
            var hp = new Dictionary<string, int> { { "Wizard3", 40 }, { "Ranger2", 1000000 }, { "Paladin1", 40 } };
            // The Ranger hits hard enough to win before sudden death takes everyone.
            TeamSetup teamA = run.Prep.BuildTeam((id, form) => new UnitDefinition(id, hp[id], id == "Ranger2" ? 100000 : 1, attackRange: 1));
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
