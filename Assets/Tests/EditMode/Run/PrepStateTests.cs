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
        public void NewShopRecruitsCatchUpAfterTheOpening(int partyLevel, int expectedRank)
        {
            var prep = NewPrep();
            for (int level = 1; level < partyLevel; level++)
            {
                prep.AddXp(RunRules.XpToNext(level));
            }

            Assert.That(prep.Party.Level, Is.EqualTo(partyLevel));
            Assert.That(prep.BuyCard(0), Is.EqualTo(PrepResult.Ok));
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

        [Test]
        public void CaughtUpShopRecruitCannotBeSoldForMoreThanItsPriceAfterSaving()
        {
            var prep = new PrepState(TieredCatalog(), 19, RICH);
            prep.AddXp(RunRules.XpToNext(1) + RunRules.XpToNext(2) + RunRules.XpToNext(3));
            Assert.That(prep.Party.Level, Is.EqualTo(4));

            int card = -1;
            for (int attempt = 0; attempt < 100 && card < 0; attempt++)
            {
                for (int i = 0; i < RunRules.SHOP_SIZE; i++)
                {
                    if (prep.Shop.CardAt(i)?.Price == 3)
                    {
                        card = i;
                        break;
                    }
                }

                if (card < 0)
                {
                    Assert.That(prep.Reroll(), Is.EqualTo(PrepResult.Ok));
                }
            }

            Assert.That(card, Is.GreaterThanOrEqualTo(0), "The level 4 shop should eventually show a 3-gold unit.");
            int goldBeforePurchase = prep.Gold;
            Assert.That(prep.BuyCard(card), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(RunRules.RecruitRankAtPartyLevel(prep.Party.Level)));

            PrepState restored = PrepState.Restore(TieredCatalog(), prep.Save());
            Assert.That(restored.SellUnit(Bench(0)), Is.EqualTo(PrepResult.Ok));
            Assert.That(restored.Gold, Is.LessThanOrEqualTo(goldBeforePurchase));
        }

        /// <summary>Plays a fixed list of actions and writes down the state (rotation, shop, gold, level) after each.</summary>
        private static List<string> Play(int seed)
        {
            var prep = new PrepState(TieredCatalog(), seed, 500);
            var log = new List<string>();
            void Note()
            {
                log.Add(string.Join("/", prep.Classes) + " | " + ShopText(prep) + " | gold " + prep.Gold + " | level " + prep.Party.Level);
            }

            Note();
            prep.Reroll();
            Note();
            prep.BuyCard(0);
            Note();
            prep.ToggleFreeze();
            prep.CompleteFight(FightOutcome.Win);
            Note();
            prep.CompleteFight(FightOutcome.Win);
            Note();
            prep.BuyXp();
            prep.BuyXp();
            Note();
            for (int i = 0; i < 6; i++)
            {
                prep.Reroll();
                prep.BuyCard(i % RunRules.SHOP_SIZE);
                prep.CompleteFight(FightOutcome.Win);
                Note();
            }

            return log;
        }

        [Test]
        public void TheSameSeedAndTheSameActionsGiveTheSameShops()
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

            Assert.That(prep.BuyCard(0), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            Assert.That(prep.MoveUnit(Bench(0), Board(0, 0)), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            prep.ToggleFreeze();
            ExpectOneChange();
            Assert.That(prep.Reroll(), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            prep.CompleteFight(FightOutcome.Win);
            ExpectOneChange();
            prep.AddGold(1);
            ExpectOneChange();
            Assert.That(prep.SellUnit(Board(0, 0)), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
        }

        [Test]
        public void RefusedActionsChangeNothingAndRaiseNoEvent()
        {
            PrepState prep = NewPrep(gold: 0);
            int events = 0;
            prep.OnChanged += () => events++;
            string shop = ShopText(prep);

            Assert.That(prep.BuyCard(0), Is.Not.EqualTo(PrepResult.Ok));
            Assert.That(prep.BuyCard(7), Is.EqualTo(PrepResult.InvalidCard));
            Assert.That(prep.Reroll(), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.SellUnit(Bench(0)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.MoveUnit(Bench(0), Board(0, 0)), Is.EqualTo(PrepResult.EmptySlot));

            Assert.That(prep.Version, Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(0));
            Assert.That(ShopText(prep), Is.EqualTo(shop));
        }
    }
}
