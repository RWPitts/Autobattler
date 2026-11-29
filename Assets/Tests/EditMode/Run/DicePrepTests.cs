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

        private static PrepState NewDicePrep(int tier = 1, int gold = RICH)
        {
            return new PrepState(UniformCatalog(tier), 1, gold);
        }

        private static RunState NewDiceRun()
        {
            return RunState.Start(Content, 1);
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

        [Test]
        public void ANewTrayHasOneFaceOfEachRunClassOnEveryDie()
        {
            PrepState prep = NewDicePrep();

            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                Assert.That(prep.Dice.FaceClass(face), Is.EqualTo(prep.Classes[face % RunRules.DIE_FACES]));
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

            prep.CompleteFight(FightOutcome.Loss, grantRolls: false);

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
        public void AClaimIsFreeAndJoinsAtTheRecruitRank()
        {
            PrepState prep = NewDicePrep(gold: 5);
            CatalogEntry shown = prep.Dice.CardAt(1);

            Assert.That(prep.ClaimFace(1), Is.EqualTo(PrepResult.Ok));

            OwnedUnit unit = prep.Roster.Get(Bench(0));
            Assert.That(unit.Entry, Is.SameAs(shown));
            Assert.That(unit.Rank, Is.EqualTo(RunRules.RecruitRankAtPartyLevel(prep.Party.Level)));
            Assert.That(prep.Gold, Is.EqualTo(5));
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS - 1));
        }

        [Test]
        public void AClaimAtAHighPartyLevelJoinsAboveTheOpeningRank()
        {
            PrepState prep = NewDicePrep();
            prep.AddXp(1000);

            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.Ok));

            int recruitRank = RunRules.RecruitRankAtPartyLevel(prep.Party.Level);
            Assert.That(recruitRank, Is.GreaterThan(RunRules.RECRUIT_RANK));
            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(recruitRank));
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
            PrepState prep = NewDicePrep();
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
                prep.AcquireUnit(entry, RunRules.RECRUIT_RANK, 0);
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
            prep.CompleteFight(FightOutcome.Win, grantRolls: false);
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
                bool isBoss = floor == RunRules.BOSS_FLOOR;
                Assert.That(RunRules.FightPay(floor, FightOutcome.Win, isBoss, 0), Is.EqualTo(RunRules.FightGold(floor, FightOutcome.Win, isBoss)), "floor " + floor);
            }

            RunState run = NewDiceRun();
            MapStop stop = RunTestPlay.GoTo(run, StopType.Fight);
            int gold = run.Prep.Gold;
            run.ResolveFight(FightOutcome.Win);

            Assert.That(run.Prep.Gold - gold, Is.EqualTo(System.Math.Min(4 + stop.Id.Floor, 12) + 2));
        }

        [TestCase(1, 3)]
        [TestCase(2, 6)]
        [TestCase(3, 9)]
        public void MerchantPricesAreThreeGoldPerTier(int tier, int expected)
        {
            Assert.That(RunRules.MerchantPrice(tier), Is.EqualTo(expected));
        }

        [Test]
        public void TheMerchantAsksThreeGoldPerTier()
        {
            RunState run = NewDiceRun();
            RunTestPlay.GoTo(run, StopType.Merchant);

            Assert.That(run.Offers, Is.Not.Empty);
            foreach (UnitOffer offer in run.Offers)
            {
                Assert.That(offer.Price, Is.EqualTo(3 * offer.Entry.Tier));
            }
        }

        [Test]
        public void ADieRollsOnlyUnitsOfTheClassItLandedOn()
        {
            var classes = new[] { (UnitClass)0, (UnitClass)1, (UnitClass)2, (UnitClass)3, (UnitClass)4, (UnitClass)5 };
            var roller = new DiceRoller(TieredCatalog(), classes);
            var die = new RecruitDie(classes);
            var random = new SeededRandom(5);

            for (int i = 0; i < 200; i++)
            {
                (int face, CatalogEntry unit) = roller.Throw(die, RunRules.MAX_PARTY_LEVEL, random);
                Assert.That(unit.Class, Is.EqualTo(die.FaceAt(face)));
            }
        }

        [Test]
        public void ADieFallsBackToTheNearestStockedTierOfItsClass()
        {
            UnitClass onlyPricey = (UnitClass)0;
            UnitClass onlyCheap = (UnitClass)1;
            var catalog = new UnitCatalog(new List<CatalogEntry>
            {
                new CatalogEntry("Pricey", 3, onlyPricey),
                new CatalogEntry("Cheap", 1, onlyCheap),
            });
            var roller = new DiceRoller(catalog, new[] { onlyPricey, onlyCheap, (UnitClass)2 });
            var random = new SeededRandom(5);

            for (int i = 0; i < 50; i++)
            {
                Assert.That(roller.Throw(Die(onlyPricey), 1, random).Unit.Id, Is.EqualTo("Pricey"));
                Assert.That(roller.Throw(Die(onlyCheap), RunRules.MAX_PARTY_LEVEL, random).Unit.Id, Is.EqualTo("Cheap"));
                Assert.That(roller.Throw(Die((UnitClass)2), RunRules.MAX_PARTY_LEVEL, random).Unit, Is.Null);
            }
        }

        private static RecruitDie Die(UnitClass unitClass)
        {
            var faces = new UnitClass[RunRules.DIE_FACES];
            for (int face = 0; face < faces.Length; face++)
            {
                faces[face] = unitClass;
            }

            return new RecruitDie(faces);
        }
    }
}
