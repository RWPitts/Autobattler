using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>The prep's Recruit dice: rolls, free claims, rethrows, passes, the run's gold and the dice roller.</summary>
    public class DicePrepTests
    {
        private static readonly RunContent Content = RunTestContent.Create(RunTestPlay.QuietEvent());

        private static PrepState NewDicePrep(int firstAct = 1, int gold = RICH)
        {
            return new PrepState(UniformCatalog(firstAct), 1, gold);
        }

        private static RunState NewDiceRun()
        {
            return RunTestPlay.StartWithoutLeader(Content, 1);
        }

        [Test]
        public void TheFirstPrepHasItsRollsAndAThrow()
        {
            PrepState prep = NewDicePrep();

            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                Assert.That(prep.Dice.CardAt(die), Is.Not.Null);
            }
        }

        [TestCase(FightOutcome.Win)]
        [TestCase(FightOutcome.Loss)]
        public void EveryLaterPrepHasThreeRolls(FightOutcome outcome)
        {
            PrepState prep = NewDicePrep();

            prep.CompleteFight(outcome);

            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_ROLLS_PER_PREP));
            Assert.That(prep.Dice.CardAt(0), Is.Not.Null);
        }

        [Test]
        public void APrepWithoutRollsHasAnEmptyThrow()
        {
            PrepState prep = NewDicePrep();

            prep.CompleteLostTry();

            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(0));
            Assert.That(prep.Dice.CardAt(0), Is.Null);
            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.NoRollsLeft));
        }

        [Test]
        public void ABossLossGivesTheRetryNoRolls()
        {
            RunState run = NewDiceRun();
            RunTestPlay.GoToBoss(run);

            Assert.That(run.ResolveFight(FightOutcome.Loss), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.RollsLeft, Is.EqualTo(0));
        }

        [Test]
        public void AClaimIsFreeAndJoinsAtTheActsStartingLevel()
        {
            PrepState prep = NewDicePrep(gold: 5);
            CatalogEntry shown = prep.Dice.CardAt(1);

            Assert.That(prep.ClaimFace(1), Is.EqualTo(PrepResult.Ok));

            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(unit.Entry, Is.SameAs(shown));
            Assert.That(unit.Rank, Is.EqualTo(RunRules.ActStartingLevel(prep.Act)));
            Assert.That(prep.Gold, Is.EqualTo(5));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 1));
        }

        [Test]
        public void AClaimThrowsTheDiceAgainWhileRollsAreLeft()
        {
            PrepState prep = NewDicePrep();
            var events = new List<string>();
            prep.OnFaceClaimed += die => events.Add("claimed " + die);
            prep.OnDiceThrown += () => events.Add("thrown");

            prep.ClaimFace(2);

            Assert.That(events, Is.EqualTo(new[] { "claimed 2", "thrown" }));
            Assert.That(prep.Dice.CardAt(0), Is.Not.Null);
        }

        [Test]
        public void TheLastRollLeavesTheThrowEmpty()
        {
            PrepState prep = FaceTestSupport.PrepWithFaces(FaceTestSupport.EveryClassFaces());
            int thrown = 0;
            prep.OnDiceThrown += () => thrown++;

            for (int roll = 0; roll < RunRules.DICE_FIRST_PREP_ROLLS; roll++)
            {
                Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.Ok));
            }

            Assert.That(thrown, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 1));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(0));
            Assert.That(prep.Dice.CardAt(0), Is.Null);
            Assert.That(BenchCount(prep), Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
        }

        [TestCase(-1)]
        [TestCase(RunRules.DICE_COUNT)]
        public void AClaimNeedsADieOfTheTray(int die)
        {
            Assert.That(NewDicePrep().ClaimFace(die), Is.EqualTo(PrepResult.InvalidCard));
        }

        [Test]
        public void AClaimNeedsABenchSlot()
        {
            PrepState prep = NewDicePrep();
            CatalogEntry entry = prep.Dice.CardAt(0);
            for (int slot = 0; slot < RunRules.BENCH_SLOTS; slot++)
            {
                prep.AcquireUnit(entry, RunRules.ActStartingLevel(prep.Act), 0);
            }

            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.BenchFull));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
        }

        [Test]
        public void ARethrowCostsTwoGoldAndKeepsTheRolls()
        {
            PrepState prep = NewDicePrep(gold: 5);
            int thrown = 0;
            prep.OnDiceThrown += () => thrown++;

            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(5 - RunRules.RETHROW_COST));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
            Assert.That(thrown, Is.EqualTo(1));
        }

        [Test]
        public void EachRethrowOfAPrepCostsOneMoreAndThePriceIsBackToTwoAfterAFightOrALostTry()
        {
            PrepState prep = NewDicePrep();
            foreach (int price in new[] { 2, 3, 4 })
            {
                int gold = prep.Gold;
                Assert.That(prep.RethrowCost, Is.EqualTo(price));
                Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
                Assert.That(gold - prep.Gold, Is.EqualTo(price));
            }

            Assert.That(prep.RethrowsThisPrep, Is.EqualTo(3));
            prep.CompleteFight(FightOutcome.Win);
            Assert.That(prep.RethrowCost, Is.EqualTo(2));

            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.RethrowCost, Is.EqualTo(3));
            prep.CompleteLostTry();
            Assert.That(prep.RethrowCost, Is.EqualTo(2));
        }

        [Test]
        public void ARethrowNeedsTheGold()
        {
            PrepState prep = NewDicePrep(gold: RunRules.RETHROW_COST - 1);

            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.Gold, Is.EqualTo(RunRules.RETHROW_COST - 1));
        }

        [Test]
        public void APassUsesARollAndThrowsAgain()
        {
            PrepState prep = NewDicePrep(gold: 5);
            var events = new List<string>();
            prep.OnRollPassed += () => events.Add("passed");
            prep.OnDiceThrown += () => events.Add("thrown");

            Assert.That(prep.PassRoll(), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 1));
            Assert.That(prep.Gold, Is.EqualTo(5));
            Assert.That(BenchCount(prep), Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(new[] { "passed", "thrown" }));
        }

        [Test]
        public void WithNoRollsLeftEveryDiceActionIsRefused()
        {
            PrepState prep = NewDicePrep();
            prep.CompleteLostTry();
            int gold = prep.Gold;

            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.NoRollsLeft));
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.NoRollsLeft));
            Assert.That(prep.PassRoll(), Is.EqualTo(PrepResult.NoRollsLeft));
            Assert.That(prep.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void ARunStartsWithTenGold()
        {
            Assert.That(RunRules.StartingGold(), Is.EqualTo(10));
            Assert.That(NewDiceRun().Prep.Gold, Is.EqualTo(10));
        }

        [Test]
        public void AFightPaysItsFullIncome()
        {
            for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
            {
                Assert.That(RunRules.FightPay(floor, FightOutcome.Win, 0), Is.EqualTo(RunRules.FightGold(floor, FightOutcome.Win)), "floor " + floor);
            }

            RunState run = NewDiceRun();
            MapStop stop = RunTestPlay.GoTo(run, StopType.Fight);
            int gold = run.Prep.Gold;
            run.ResolveFight(FightOutcome.Win);

            Assert.That(run.Prep.Gold - gold, Is.EqualTo(System.Math.Min(4 + stop.Id.Floor, 12) + 2));
        }

        [Test]
        public void ADieRollsOnlyUnitsOfTheClassItLandedOn()
        {
            var classes = new[] { (UnitClass)0, (UnitClass)1, (UnitClass)2, (UnitClass)3, (UnitClass)4, (UnitClass)5 };
            var roller = new DiceRoller(WaveCatalog(), classes);
            var die = new RecruitDie(System.Array.ConvertAll(classes, DieFace.Of));
            var random = new SeededRandom(5);

            for (int i = 0; i < 200; i++)
            {
                int face = roller.RollFace(random);
                CatalogEntry unit = roller.RollUnit(die.FaceAt(face).Class, RunRules.ACT_COUNT, random);
                Assert.That(unit.Class, Is.EqualTo(die.FaceAt(face).Class));
            }
        }

        [Test]
        public void ADieRollsOnlyUnitsInTheActsPoolAndEachOneComesUp()
        {
            UnitClass twoWaves = (UnitClass)0;
            UnitClass laterOnly = (UnitClass)1;
            var catalog = new UnitCatalog(new List<CatalogEntry>
            {
                new CatalogEntry("First", 1, twoWaves),
                new CatalogEntry("Second", 4, twoWaves),
                new CatalogEntry("Later", 7, laterOnly),
            });
            var roller = new DiceRoller(catalog, new[] { twoWaves, laterOnly, (UnitClass)2 });
            var random = new SeededRandom(5);
            var seenInAct4 = new HashSet<string>();

            for (int i = 0; i < 200; i++)
            {
                Assert.That(roller.RollUnit(twoWaves, 1, random).Id, Is.EqualTo("First"));
                Assert.That(roller.RollUnit(laterOnly, 6, random), Is.Null);
                Assert.That(roller.RollUnit(laterOnly, 7, random).Id, Is.EqualTo("Later"));
                Assert.That(roller.RollUnit((UnitClass)2, RunRules.ACT_COUNT, random), Is.Null);
                seenInAct4.Add(roller.RollUnit(twoWaves, 4, random).Id);
            }

            Assert.That(seenInAct4, Is.EquivalentTo(new[] { "First", "Second" }));
        }
    }
}
