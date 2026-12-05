using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestContent;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Event choices (what they do, and when they are unavailable) and the camp.</summary>
    public class RunEventTests
    {
        private static EventDefinition Shrine()
        {
            return Event(
                "shrine",
                Choice("gold", EventEffect.Gold(4)),
                Choice("bargain", EventEffect.Hearts(-2), EventEffect.RandomUnit(3)),
                Choice("pay", EventEffect.Gold(-3), EventEffect.Xp(4)));
        }

        private static bool HasEventStop(ActMap map)
        {
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    if (stop.Type == StopType.Event)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>A run standing at an event stop whose event is the given one (a run's only event, so every event stop uses it).</summary>
        private static RunState AtEvent(EventDefinition definition, int hearts = RunRules.STARTING_HEARTS)
        {
            RunContent content = Create(definition);
            RunState run = WithHearts(RunTestPlay.StartWithoutLeader(content, 2), content, hearts);
            GoTo(run, StopType.Event);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Event));
            return run;
        }

        private static RunState AtCamp(int hearts = RunRules.STARTING_HEARTS)
        {
            RunContent content = Create(QuietEvent());
            RunState run = WithHearts(RunTestPlay.StartWithoutLeader(content, 1), content, hearts);
            GoTo(run, StopType.Camp);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
            return run;
        }

        [Test]
        public void ArrivingAtAnEventShowsItsEventAndNothingElseDoes()
        {
            RunState run = AtEvent(Shrine());

            Assert.That(run.CurrentEvent.Id, Is.EqualTo("shrine"));
            Assert.That(run.CurrentEvent.Choices.Count, Is.EqualTo(3));
            Assert.That(NewRun().CurrentEvent, Is.Null);
        }

        [Test]
        public void AGoldChoiceGivesTheGoldAndReturnsToTheMap()
        {
            RunState run = AtEvent(Shrine());
            int gold = run.Prep.Gold;

            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(gold + 4));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.CurrentEvent, Is.Null);
        }

        [Test]
        public void AHeartsForAUnitChoiceCostsTwoHeartsAndGivesARandomUnitOfTheRunsClassesAtThatRank()
        {
            RunState run = AtEvent(Shrine());

            Assert.That(run.ChooseEvent(1), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - 2));
            OwnedUnit unit = run.Prep.Roster.Get(RunTestSupport.Bench(0));
            Assert.That(unit, Is.Not.Null);
            Assert.That(unit.Rank, Is.EqualTo(System.Math.Max(3, RunRules.RecruitRankAtPartyLevel(run.Prep.Party.Level))));
            Assert.That(new List<UnitClass>(run.Prep.Classes), Does.Contain(unit.Entry.Class));
        }

        [Test]
        public void ARandomGearChoiceGivesANormalPieceToTheArmory()
        {
            RunState run = AtEvent(Event("smithy", Choice("take", EventEffect.RandomGear()), Choice("leave")));

            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Armory.Pieces.Count, Is.EqualTo(1));
            Assert.That(run.Prep.Gear.Find(run.Prep.Armory.Pieces[0]).Kind, Is.EqualTo(GearKind.Normal));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void AGearChoiceCountsItsPiecesAndIsNotStoppedByAFullBench()
        {
            EventChoice choice = Choice("take", EventEffect.RandomGear(), EventEffect.RandomGear());
            RunState run = AtEvent(Event("smithy", choice, Choice("leave")));
            FillBench(run, Create());

            Assert.That(choice.GearCount, Is.EqualTo(2));
            Assert.That(run.CheckEventChoice(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Prep.Armory.Pieces.Count, Is.EqualTo(2));
        }

        [Test]
        public void AChoiceThatCostsGoldAndGivesXpDoesBoth()
        {
            RunState run = AtEvent(Shrine());
            int gold = run.Prep.Gold;
            int xp = TotalXp(run.Prep.Party);

            Assert.That(run.ChooseEvent(2), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(gold - 3));
            Assert.That(TotalXp(run.Prep.Party) - xp, Is.EqualTo(4));
        }

        [Test]
        public void AHeartsChoiceGivesHeartsWithNoCap()
        {
            EventDefinition heal = Event("heal", Choice("drink", EventEffect.Hearts(2)), Choice("leave"));
            RunState full = AtEvent(heal);
            RunState hurt = AtEvent(heal, 2);

            full.ChooseEvent(0);
            hurt.ChooseEvent(0);

            Assert.That(full.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS + 2));
            Assert.That(hurt.Hearts, Is.EqualTo(4));
        }

        [Test]
        public void AChoiceWithNoEffectsChangesNothing()
        {
            RunState run = AtEvent(QuietEvent());
            int gold = run.Prep.Gold;
            int xp = TotalXp(run.Prep.Party);

            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
            Assert.That(TotalXp(run.Prep.Party), Is.EqualTo(xp));
            Assert.That(RunTestSupport.BenchCount(run.Prep), Is.EqualTo(0));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void ARandomUnitComesFromTheRunsClassesWhateverItsPrice()
        {
            EventDefinition gift = Event("gift", Choice("take", EventEffect.RandomUnit(1)), Choice("leave"));
            var prices = new HashSet<int>();

            for (int seed = 1; seed <= 60; seed++)
            {
                RunState run = NewRun(seed, gift);
                if (!HasEventStop(run.Map))
                {
                    continue;
                }

                GoTo(run, StopType.Event);
                run.ChooseEvent(0);
                CatalogEntry entry = run.Prep.Roster.Get(RunTestSupport.Bench(0)).Entry;
                Assert.That(new List<UnitClass>(run.Prep.Classes), Does.Contain(entry.Class), "seed " + seed);
                prices.Add(entry.Tier);
            }

            Assert.That(prices.Count, Is.EqualTo(3), "units of every tier were given");
        }

        [Test]
        public void AChoiceThatCostsMoreHeartsThanThePlayerHasIsUnavailable()
        {
            RunState run = AtEvent(Shrine(), 1);
            string before = Json(run);

            Assert.That(run.CheckEventChoice(1), Is.EqualTo(RunResult.NotEnoughHearts));
            Assert.That(run.ChooseEvent(1), Is.EqualTo(RunResult.NotEnoughHearts));

            Assert.That(Json(run), Is.EqualTo(before), "nothing changed");
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Event));
            Assert.That(run.CheckEventChoice(0), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void AChoiceCanSpendEveryHeartAndTheRunGoesOn()
        {
            RunState run = AtEvent(Shrine(), 2);

            Assert.That(run.ChooseEvent(1), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(0));
            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void AChoiceThatCostsMoreGoldThanThePlayerHasIsUnavailable()
        {
            RunState run = AtEvent(Shrine());
            run.Prep.SpendGold(run.Prep.Gold - 2);

            Assert.That(run.CheckEventChoice(2), Is.EqualTo(RunResult.NotEnoughGold));
            Assert.That(run.ChooseEvent(2), Is.EqualTo(RunResult.NotEnoughGold));
            Assert.That(run.Prep.Gold, Is.EqualTo(2));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Event));

            run.Prep.AddGold(1);
            Assert.That(run.CheckEventChoice(2), Is.EqualTo(RunResult.Ok), "exactly enough gold is enough");
        }

        [Test]
        public void AChoiceThatGivesGoldWhileCostingGoldIsJudgedOnTheTotal()
        {
            EventDefinition swap = Event("swap", Choice("trade", EventEffect.Gold(-5), EventEffect.Gold(8)), Choice("leave"));
            RunState run = AtEvent(swap);
            run.Prep.SpendGold(run.Prep.Gold);

            Assert.That(run.CheckEventChoice(0), Is.EqualTo(RunResult.Ok));
            run.ChooseEvent(0);

            Assert.That(run.Prep.Gold, Is.EqualTo(3));
        }

        [Test]
        public void AChoiceGivingAUnitIsUnavailableWithAFullBenchUntilASlotIsFreed()
        {
            RunContent content = Create(Shrine());
            RunState run = RunTestPlay.StartWithoutLeader(content, 2);
            GoTo(run, StopType.Event);
            FillBench(run, content);

            Assert.That(run.CheckEventChoice(1), Is.EqualTo(RunResult.BenchFull));
            Assert.That(run.ChooseEvent(1), Is.EqualTo(RunResult.BenchFull));
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));

            run.Prep.ReleaseUnit(RunTestSupport.Bench(0));
            Assert.That(run.CheckEventChoice(1), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void ABadChoiceIndexOrPhaseIsRefused()
        {
            RunState run = AtEvent(Shrine());

            Assert.That(run.CheckEventChoice(-1), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.ChooseEvent(3), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(NewRun().CheckEventChoice(0), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(NewRun().ChooseEvent(0), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void ACampRestoresThreeHearts()
        {
            RunState run = AtCamp(2);
            Assert.That(run.Hearts, Is.EqualTo(2));

            Assert.That(run.CampRest(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(2 + RunRules.CAMP_HEARTS));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void ACampHasNoHeartCap()
        {
            RunState run = AtCamp();

            Assert.That(run.CampRest(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS + RunRules.CAMP_HEARTS));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void ACampCanGiveFourXpInstead()
        {
            RunState run = AtCamp(7);
            int xp = TotalXp(run.Prep.Party);

            Assert.That(run.CampTrain(), Is.EqualTo(RunResult.Ok));

            Assert.That(TotalXp(run.Prep.Party) - xp, Is.EqualTo(4));
            Assert.That(run.Hearts, Is.EqualTo(7));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
        }

        [Test]
        public void ACampOnlyWorksAtACamp()
        {
            RunState run = NewRun();

            Assert.That(run.CampRest(), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.CampTrain(), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));
        }

        [Test]
        public void ACampCannotBeUsedTwice()
        {
            RunState run = AtCamp(2);
            run.CampRest();

            Assert.That(run.CampRest(), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.CampTrain(), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.Hearts, Is.EqualTo(2 + RunRules.CAMP_HEARTS));
        }
    }
}
