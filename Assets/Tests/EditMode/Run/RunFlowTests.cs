using System.Collections.Generic;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Starting a run, moving over the map, and what a fight's result does (gold, wounds, deaths, the boss).</summary>
    public class RunFlowTests
    {
        [Test]
        public void ARunStartsWithTenHeartsTenGoldAndNothingChosenYet()
        {
            RunState run = NewRun();

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.Hearts, Is.EqualTo(10));
            Assert.That(run.Prep.Gold, Is.EqualTo(10));
            Assert.That(run.Position, Is.Null);
            Assert.That(run.FloorReached, Is.EqualTo(0));
            Assert.That(run.FightsWon + run.FightsLost + run.FightsDrawn, Is.EqualTo(0));
        }

        [Test]
        public void AtTheStartAnyStopOfFloorOneCanBeChosen()
        {
            RunState run = NewRun();

            Assert.That(run.Choices.Count, Is.EqualTo(run.Map.Floor(1).Count));
            for (int i = 0; i < run.Choices.Count; i++)
            {
                Assert.That(run.Choices[i], Is.EqualTo(new StopId(1, i)));
            }
        }

        [Test]
        public void MovingToAFightStartsItsPrepWithItsEnemyGroup()
        {
            RunState run = NewRun();
            StopId stop = run.Choices[0];

            Assert.That(run.MoveTo(stop), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            Assert.That(run.Position, Is.EqualTo(stop));
            Assert.That(run.FloorReached, Is.EqualTo(1));
            Assert.That(run.CurrentGroup.Id, Is.EqualTo(run.Map.Stop(stop).GroupId));
            Assert.That(run.CurrentGroup.Stage, Is.EqualTo(GroupStage.Early));
        }

        [Test]
        public void OnlyTheLinkedStopsCanBeMovedTo()
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);
            run.ResolveFight(FightOutcome.Win);
            IReadOnlyList<StopId> links = run.CurrentStop.Links;

            Assert.That(run.Choices, Is.EqualTo(links));
            StopId notLinked = default;
            for (int i = 0; i < run.Map.Floor(2).Count; i++)
            {
                if (!new List<StopId>(links).Contains(new StopId(2, i)))
                {
                    notLinked = new StopId(2, i);
                }
            }

            if (notLinked.Floor != 0)
            {
                Assert.That(run.MoveTo(notLinked), Is.EqualTo(RunResult.NotLinked));
                Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            }

            Assert.That(run.MoveTo(links[0]), Is.EqualTo(RunResult.Ok));
        }

        [TestCase(1, 9)]
        [TestCase(2, 0)]
        [TestCase(14, 0)]
        [TestCase(0, 0)]
        [TestCase(1, -1)]
        public void AStopThatIsNotOnFloorOneCannotBeChosenAtTheStart(int floor, int index)
        {
            RunState run = NewRun();

            Assert.That(run.MoveTo(new StopId(floor, index)), Is.EqualTo(RunResult.NotLinked));
            Assert.That(run.Position, Is.Null);
        }

        [Test]
        public void MovingIsRefusedWhileThePlayerIsBusyAtAStop()
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);
            StopId here = run.Position.Value;

            Assert.That(run.Choices, Is.Empty);
            Assert.That(run.MoveTo(new StopId(1, 1)), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.Position, Is.EqualTo(here));
        }

        [Test]
        public void TheFloorReachedFollowsTheFurthestStop()
        {
            RunState run = NewRun(3);

            GoTo(run, StopType.Merchant);

            Assert.That(run.FloorReached, Is.EqualTo(run.CurrentStop.Id.Floor));
            Assert.That(run.FloorReached, Is.GreaterThanOrEqualTo(RunRules.MERCHANT_FIRST_FLOOR));
        }

        [TestCase(1, FightOutcome.Win, 7)]
        [TestCase(1, FightOutcome.Draw, 5)]
        [TestCase(1, FightOutcome.Loss, 5)]
        [TestCase(5, FightOutcome.Win, 11)]
        [TestCase(5, FightOutcome.Loss, 9)]
        [TestCase(8, FightOutcome.Draw, 12)]
        [TestCase(9, FightOutcome.Loss, 12)]
        [TestCase(9, FightOutcome.Win, 14)]
        [TestCase(13, FightOutcome.Draw, 12)]
        [TestCase(14, FightOutcome.Win, 14)]
        public void AFightPaysFourPlusTheFloorCappedAtTwelveAndTwoMoreForAWin(int floor, FightOutcome outcome, int gold)
        {
            Assert.That(RunRules.FightGold(floor, outcome), Is.EqualTo(gold));
            Assert.That(RunRules.FightGold(floor, outcome, false), Is.EqualTo(gold));
        }

        [TestCase(FightOutcome.Win, 14)]
        [TestCase(FightOutcome.Draw, 0)]
        [TestCase(FightOutcome.Loss, 0)]
        public void TheBossPaysNothingUnlessItIsBeaten(FightOutcome outcome, int gold)
        {
            Assert.That(RunRules.FightGold(RunRules.BOSS_FLOOR, outcome, true), Is.EqualTo(gold));
        }

        [TestCase(FightOutcome.Win, 7)]
        [TestCase(FightOutcome.Draw, 5)]
        [TestCase(FightOutcome.Loss, 5)]
        public void ARunsFirstFightPaysIntoThePrepGold(FightOutcome outcome, int paid)
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);

            run.ResolveFight(outcome);

            Assert.That(run.Prep.Gold, Is.EqualTo(10 + paid));
        }

        [TestCase(FightOutcome.Win, 2)]
        [TestCase(FightOutcome.Loss, 0)]
        public void AFightOnALaterFloorPaysThatFloorsIncome(FightOutcome outcome, int winBonus)
        {
            RunState run = NewRun(4);
            MapStop stop = GoTo(run, s => s.Type == StopType.Fight && s.Id.Floor >= 5, "fight from floor 5");
            int before = run.Prep.Gold;

            run.ResolveFight(outcome);

            Assert.That(run.Prep.Gold - before, Is.EqualTo(System.Math.Min(4 + stop.Id.Floor, 12) + winBonus));
        }

        [Test]
        public void AWinKeepsEveryHeartAndCountsAsAWin()
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);

            run.ResolveFight(FightOutcome.Win);

            Assert.That(run.Hearts, Is.EqualTo(10));
            Assert.That((run.FightsWon, run.FightsLost, run.FightsDrawn), Is.EqualTo((1, 0, 0)));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void ADrawCostsNothing()
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);

            run.ResolveFight(FightOutcome.Draw);

            Assert.That(run.Hearts, Is.EqualTo(10));
            Assert.That((run.FightsWon, run.FightsLost, run.FightsDrawn), Is.EqualTo((0, 0, 1)));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void ALossCostsNoHeartsByItselfAndWithNoUnitDeadTheRunGoesOn()
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);

            run.ResolveFight(FightOutcome.Loss);

            Assert.That(run.Hearts, Is.EqualTo(10));
            Assert.That((run.FightsWon, run.FightsLost, run.FightsDrawn), Is.EqualTo((0, 1, 0)));
            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [TestCase(FightOutcome.Win)]
        [TestCase(FightOutcome.Draw)]
        [TestCase(FightOutcome.Loss)]
        public void EveryFightGivesTwoXpAndARefreshedShop(FightOutcome outcome)
        {
            RunState run = NewRun();
            int refreshes = 0;
            run.Prep.OnShopRefreshed += () => refreshes++;
            run.MoveTo(run.Choices[0]);
            int xpBefore = TotalXp(run.Prep.Party);

            run.ResolveFight(outcome);

            Assert.That(TotalXp(run.Prep.Party) - xpBefore, Is.EqualTo(RunRules.FIGHT_XP));
            Assert.That(refreshes, Is.EqualTo(1));
        }

        [Test]
        public void AFrozenShopStaysThroughTheFightButTheGoldIsStillPaid()
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);
            run.Prep.ToggleFreeze();
            string cards = RunTestSupport.ShopText(run.Prep);

            run.ResolveFight(FightOutcome.Win);

            Assert.That(RunTestSupport.ShopText(run.Prep), Is.EqualTo(cards.Replace(" frozen", string.Empty)));
            Assert.That(run.Prep.Gold, Is.EqualTo(17));
        }

        [Test]
        public void AFightCanOnlyBeResolvedDuringItsPrep()
        {
            RunState run = NewRun();

            Assert.That(run.ResolveFight(FightOutcome.Win), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.Prep.Gold, Is.EqualTo(10));
        }

        [Test]
        public void LosingEveryUnitAndLettingThemGoEndsTheRunAsLost()
        {
            RunState run = NewRun(1, QuietEvent());
            run.MoveTo(run.Choices[0]);
            PlaceUnit(run, BoardSlot(0));
            PlaceUnit(run, BoardSlot(1));

            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0), BoardSlot(1) });
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            run.LetGo(0);
            run.LetGo(1);
            run.ConfirmFallen();

            Assert.That(run.Status, Is.EqualTo(RunStatus.Lost));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Over));
            Assert.That(run.Hearts, Is.EqualTo(10), "hearts have nothing to do with the end");
            Assert.That(run.FightsLost, Is.EqualTo(1));
        }

        [Test]
        public void ADeadRunRefusesEveryAction()
        {
            RunState run = NewRun(1, QuietEvent());
            run.MoveTo(run.Choices[0]);
            PlaceUnit(run, BoardSlot(0));
            run.ResolveFight(FightOutcome.Loss, new[] { BoardSlot(0) });
            run.LetGo(0);
            run.ConfirmFallen();

            Assert.That(run.Status, Is.EqualTo(RunStatus.Lost));
            Assert.That(run.MoveTo(new StopId(1, 0)), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.ResolveFight(FightOutcome.Win), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.CampRest(), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.BringBack(0), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.ConfirmFallen(), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void TheBossHasItsOwnGroupOnFloorFourteen()
        {
            RunState run = NewRun();

            GoToBoss(run);

            Assert.That(run.CurrentStop.Id.Floor, Is.EqualTo(RunRules.BOSS_FLOOR));
            Assert.That(run.CurrentGroup.Kind, Is.EqualTo(GroupKind.Boss));
            Assert.That(run.Choices, Is.Empty);
        }

        [Test]
        public void BeatingTheBossWinsTheRun()
        {
            RunState run = NewRun();
            GoToBoss(run);

            run.ResolveFight(FightOutcome.Win);

            Assert.That(run.Status, Is.EqualTo(RunStatus.Won));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Over));
            Assert.That(run.FloorReached, Is.EqualTo(RunRules.BOSS_FLOOR));
        }

        [Test]
        public void ALossToTheBossPaysNoGoldAndTheFightIsPreppedAgain()
        {
            RunState run = NewRun();
            GoToBoss(run);
            int gold = run.Prep.Gold;

            Assert.That(run.ResolveFight(FightOutcome.Loss), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(10));
            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            Assert.That(run.CurrentStop.Type, Is.EqualTo(StopType.Boss));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold), "no income and no bonus");
        }

        [Test]
        public void ADrawAtTheBossPaysNoGoldCountsAsADrawAndTheFightIsPreppedAgain()
        {
            RunState run = NewRun();
            GoToBoss(run);
            int gold = run.Prep.Gold;
            int drawn = run.FightsDrawn;

            Assert.That(run.ResolveFight(FightOutcome.Draw), Is.EqualTo(RunResult.Ok));

            Assert.That(run.FightsDrawn, Is.EqualTo(drawn + 1), "it still counts as a draw, not a loss");
            Assert.That(run.FightsLost, Is.EqualTo(0));
            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            Assert.That(run.CurrentStop.Type, Is.EqualTo(StopType.Boss));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void TheBossCannotBeFarmedForGold()
        {
            RunState run = NewRun();
            GoToBoss(run);
            int gold = run.Prep.Gold;

            for (int i = 0; i < 6; i++)
            {
                run.ResolveFight(i % 2 == 0 ? FightOutcome.Draw : FightOutcome.Loss);
                Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            }

            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
            Assert.That(run.Hearts, Is.EqualTo(10));
        }

        [Test]
        public void ADrawAtAnEliteCostsNothingAndSendsThePlayerBackToTheMap()
        {
            RunState run = NewRun();
            GoTo(run, StopType.Elite);
            int gold = run.Prep.Gold;

            run.ResolveFight(FightOutcome.Draw);

            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.Prep.Gold, Is.GreaterThan(gold), "only the boss pays nothing for a draw");
        }

        [Test]
        public void TheBossCanBeBeatenAfterLosingToIt()
        {
            RunState run = NewRun();
            GoToBoss(run);
            run.ResolveFight(FightOutcome.Loss);
            run.ResolveFight(FightOutcome.Draw);

            run.ResolveFight(FightOutcome.Win);

            Assert.That(run.Status, Is.EqualTo(RunStatus.Won));
            Assert.That(run.Hearts, Is.EqualTo(10), "losing costs no hearts by itself");
        }

        [Test]
        public void EveryFightGetsItsOwnSimulationSeed()
        {
            RunState run = NewRun();
            GoToBoss(run);
            var seeds = new HashSet<int>();

            for (int i = 0; i < 3; i++)
            {
                Assert.That(seeds.Add(run.FightSeed), Is.True);
                run.ResolveFight(FightOutcome.Draw);
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameFightSeeds()
        {
            RunState first = NewRun(7);
            RunState second = NewRun(7);
            RunState other = NewRun(8);

            Assert.That(second.FightSeed, Is.EqualTo(first.FightSeed));
            Assert.That(other.FightSeed, Is.Not.EqualTo(first.FightSeed));
        }

        [Test]
        public void SavePointsComeOnArrivingAtAStopAndAfterEachFightButNotWhenTheRunEnds()
        {
            RunState run = NewRun();
            int savePoints = 0;
            run.OnSavePoint += () => savePoints++;

            run.MoveTo(run.Choices[0]);
            Assert.That(savePoints, Is.EqualTo(1), "arriving");

            run.ResolveFight(FightOutcome.Win);
            Assert.That(savePoints, Is.EqualTo(2), "after the fight");

            GoToBoss(run);
            int beforeTheBossFight = savePoints;
            run.ResolveFight(FightOutcome.Win);
            Assert.That(run.Status, Is.EqualTo(RunStatus.Won));
            Assert.That(savePoints, Is.EqualTo(beforeTheBossFight), "the run ended");
        }

        [Test]
        public void VersionAndOnChangedMoveOnWithEverySuccessfulActionAndNotWithARefusedOne()
        {
            RunState run = NewRun();
            int changes = 0;
            run.OnChanged += () => changes++;
            int version = run.Version;

            run.ResolveFight(FightOutcome.Win);
            Assert.That(run.Version, Is.EqualTo(version));
            Assert.That(changes, Is.EqualTo(0));

            run.MoveTo(run.Choices[0]);
            Assert.That(run.Version, Is.EqualTo(version + 1));
            Assert.That(changes, Is.EqualTo(1));
        }
    }
}
