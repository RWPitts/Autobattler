using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class PrepStateTests
    {
        [TestCase(1, 2)]
        [TestCase(2, 2)]
        [TestCase(3, 4)]
        [TestCase(4, 5)]
        [TestCase(5, 6)]
        [TestCase(6, 7)]
        public void NewDiceRecruitsCatchUpAfterTheOpening(int partyLevel, int expectedRank)
        {
            var prep = NewPrep();
            for (int level = 1; level < partyLevel; level++)
            {
                prep.AddXp(RunRules.XpToNext(level));
            }

            Assert.That(prep.Party.Level, Is.EqualTo(partyLevel));
            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(expectedRank));
        }

        [TestCase(1, 1, 2)]
        [TestCase(1, 3, 3)]
        [TestCase(4, 3, 5)]
        [TestCase(5, 3, 6)]
        public void EventRecruitsKeepTheirAuthoredRankOrCatchUp(int partyLevel, int authoredRank, int expectedRank)
        {
            Assert.That(RunRules.RewardRecruitRank(authoredRank, partyLevel), Is.EqualTo(expectedRank));
        }

        [TestCase(1, 3)]
        [TestCase(4, 4)]
        [TestCase(8, 8)]
        public void MerchantOffersKeepTheirRankThreeFloor(int recruitRank, int expectedRank)
        {
            var prep = NewPrep();
            var roller = new OfferRoller(UniformCatalog(), prep.Classes);
            UnitOffer[] offers = roller.MerchantOffers(new SeededRandom(17), recruitRank);

            Assert.That(offers, Has.Length.EqualTo(RunRules.OFFER_SIZE));
            foreach (UnitOffer offer in offers)
            {
                Assert.That(offer.Rank, Is.EqualTo(expectedRank));
            }
        }

        [TestCase(1)]
        [TestCase(3)]
        public void EliteOffersUseTheCurrentCatchUpRank(int recruitRank)
        {
            var prep = NewPrep();
            var roller = new OfferRoller(UniformCatalog(), prep.Classes);
            UnitOffer[] offers = roller.EliteOffers(new SeededRandom(23), recruitRank);

            Assert.That(offers, Has.Length.EqualTo(RunRules.OFFER_SIZE));
            foreach (UnitOffer offer in offers)
            {
                Assert.That(offer.Rank, Is.EqualTo(recruitRank));
            }
        }

        /// <summary>Plays a fixed list of actions and writes down the state (rotation, dice, gold, level) after each.</summary>
        private static List<string> Play(int seed)
        {
            var prep = new PrepState(TieredCatalog(), seed, 500);
            var log = new List<string>();
            void Note()
            {
                log.Add(string.Join("/", prep.Classes) + " | " + DiceText(prep) + " | gold " + prep.Gold + " | level " + prep.Party.Level);
            }

            Note();
            prep.Rethrow();
            Note();
            prep.ClaimFace(0);
            Note();
            prep.PassRoll();
            prep.CompleteFight(FightOutcome.Win);
            Note();
            prep.CompleteFight(FightOutcome.Win);
            Note();
            prep.BuyXp();
            prep.BuyXp();
            Note();
            for (int i = 0; i < 6; i++)
            {
                prep.Rethrow();
                prep.ClaimFace(i % RunRules.DICE_COUNT);
                prep.CompleteFight(FightOutcome.Win);
                Note();
            }

            return log;
        }

        [Test]
        public void TheSameSeedAndTheSameActionsGiveTheSameThrows()
        {
            Assert.That(Play(21), Is.EqualTo(Play(21)));
        }

        [Test]
        public void DifferentSeedsGiveDifferentRuns()
        {
            Assert.That(Play(21), Is.Not.EqualTo(Play(22)));
        }

        [Test]
        public void SeedsGiveManyDifferentRotations()
        {
            var rotations = new HashSet<string>();
            for (int seed = 1; seed <= 30; seed++)
            {
                rotations.Add(string.Join("/", NewPrep(seed: seed).Classes));
            }

            Assert.That(rotations.Count, Is.GreaterThanOrEqualTo(10));
        }

        [Test]
        public void EverySuccessfulActionRaisesTheVersionAndTheEventOnce()
        {
            PrepState prep = NewPrep(gold: 100);
            int events = 0;
            prep.OnChanged += () => events++;
            int expected = 0;
            void ExpectOneChange()
            {
                expected++;
                Assert.That(prep.Version, Is.EqualTo(expected));
                Assert.That(events, Is.EqualTo(expected));
            }

            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            Assert.That(prep.MoveUnit(Bench(0), Board(0, 0)), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            Assert.That(prep.PassRoll(), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            prep.CompleteFight(FightOutcome.Win);
            ExpectOneChange();
            prep.AddGold(1);
            ExpectOneChange();
            Assert.That(prep.ReleaseUnit(Board(0, 0)), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
        }

        [Test]
        public void RefusedActionsChangeNothingAndRaiseNoEvent()
        {
            PrepState prep = NewPrep(gold: 0);
            int events = 0;
            prep.OnChanged += () => events++;
            string dice = DiceText(prep);

            Assert.That(prep.ClaimFace(7), Is.EqualTo(PrepResult.InvalidCard));
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.ReleaseUnit(Bench(0)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.MoveUnit(Bench(0), Board(0, 0)), Is.EqualTo(PrepResult.EmptySlot));

            Assert.That(prep.Version, Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(0));
            Assert.That(DiceText(prep), Is.EqualTo(dice));
        }
    }
}
