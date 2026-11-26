using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
        /// <summary>What an elite win offers (a free pick of 3 units) and what the merchant sells (3 units at catch-up rank, with a rank 3 floor, for 3 times the price).</summary>
    public class RunRewardTests
    {
        /// <summary>Quiet events, so no event on the way to a stop hands the player a unit or changes hearts.</summary>
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());

        /// <summary>Walks to the nearest elite, wins its fight and stands at its reward.</summary>
        private static RunState AtEliteReward(int seed = 1, RunContent content = null)
        {
            RunState run = RunState.Start(content ?? Content, seed);
            GoTo(run, StopType.Elite);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            run.ResolveFight(FightOutcome.Win);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            return run;
        }

        private static RunState AtMerchant(int seed = 1)
        {
            RunState run = RunState.Start(Content, seed);
            GoTo(run, StopType.Merchant);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Merchant));
            run.Prep.AddGold(100);
            return run;
        }

        private static int OfferedCount(RunState run)
        {
            int count = 0;
            foreach (UnitOffer offer in run.Offers)
            {
                count += offer == null ? 0 : 1;
            }

            return count;
        }

        [Test]
        public void AnEliteWinOffersThreeFreeRecruitsOfTheRunsClasses()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                RunState run = AtEliteReward(seed);
                var classes = new List<UnitClass>(run.Prep.Classes);

                Assert.That(run.Offers.Count, Is.EqualTo(3), "seed " + seed);
                foreach (UnitOffer offer in run.Offers)
                {
                    Assert.That(classes, Does.Contain(offer.Entry.Class), "seed " + seed);
                    Assert.That(offer.Rank, Is.EqualTo(RunRules.RecruitRankAtPartyLevel(run.Prep.Party.Level)));
                    Assert.That(offer.Price, Is.EqualTo(0));
                }
            }
        }

        [Test]
        public void TheThreeOfferedUnitsAreDifferentUnits()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                RunState run = AtEliteReward(seed);
                var ids = new HashSet<string>();
                foreach (UnitOffer offer in run.Offers)
                {
                    ids.Add(offer.Entry.Id);
                }

                Assert.That(ids.Count, Is.EqualTo(3), "seed " + seed);
            }
        }

        [Test]
        public void OneOfferedUnitIsAlwaysFromTheHighestPriceTier()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                RunState run = AtEliteReward(seed);

                Assert.That(MostExpensiveOffer(run), Is.EqualTo(RunRules.PRICE_TIERS), "seed " + seed);
            }
        }

        [Test]
        public void TheHighestTierIsTheHighestTheRunsClassesActuallyHave()
        {
            var entries = new List<CatalogEntry>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                entries.Add(new CatalogEntry("Cheap" + i, 1, (UnitClass)i));
                entries.Add(new CatalogEntry("Mid" + i, 2, (UnitClass)i));
            }

            var content = new RunContent(new UnitCatalog(entries), RunTestContent.Groups(), new EventCatalog(RunTestContent.DefaultEvents()));

            for (int seed = 1; seed <= 20; seed++)
            {
                Assert.That(MostExpensiveOffer(AtEliteReward(seed, content)), Is.EqualTo(2), "seed " + seed);
            }
        }

        [Test]
        public void TakingAnEliteOfferGivesTheUnitForFreeAndEndsTheReward()
        {
            RunState run = AtEliteReward();
            UnitOffer offer = run.Offers[1];
            int gold = run.Prep.Gold;

            Assert.That(run.TakeOffer(1), Is.EqualTo(RunResult.Ok));

            OwnedUnit unit = run.Prep.Roster.Get(RunTestSupport.Bench(0));
            Assert.That(unit.Entry, Is.SameAs(offer.Entry));
            Assert.That(unit.Rank, Is.EqualTo(RunRules.RecruitRankAtPartyLevel(run.Prep.Party.Level)));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.Offers, Is.Empty);
        }

        [Test]
        public void SkippingAnEliteRewardTakesNothing()
        {
            RunState run = AtEliteReward();

            Assert.That(run.SkipReward(), Is.EqualTo(RunResult.Ok));

            Assert.That(RunTestSupport.BenchCount(run.Prep), Is.EqualTo(0));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.Offers, Is.Empty);
            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void OnlyAnEliteWinEarnsAReward()
        {
            foreach (FightOutcome outcome in new[] { FightOutcome.Draw, FightOutcome.Loss })
            {
                RunState run = RunState.Start(Content, 1);
                GoTo(run, StopType.Elite);

                run.ResolveFight(outcome);

                Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop), outcome.ToString());
                Assert.That(run.Offers, Is.Empty);
            }
        }

        [Test]
        public void AnOrdinaryFightWinEarnsNoReward()
        {
            RunState run = RunState.Start(Content, 1);
            run.MoveTo(run.Choices[0]);

            run.ResolveFight(FightOutcome.Win);

            Assert.That(run.Offers, Is.Empty);
        }

        [Test]
        public void TheOfferIsRefusedForAnIndexThatDoesNotExistAndOutsideAReward()
        {
            RunState run = AtEliteReward();

            Assert.That(run.TakeOffer(-1), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.TakeOffer(3), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            Assert.That(run.LeaveMerchant(), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(NewRun().TakeOffer(0), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void AnOfferForAUnitTheRunOwnsIsJustAnotherUnitOnTheBench()
        {
            RunState run = AtEliteReward();
            CatalogEntry entry = run.Offers[0].Entry;
            run.Prep.AcquireUnit(entry, 1, 0);
            run.Prep.AcquireUnit(entry, 1, 0);

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok));

            Assert.That(RunTestSupport.BenchCount(run.Prep), Is.EqualTo(3), "nothing merges");
            Assert.That(run.Prep.Roster.Get(RunTestSupport.Bench(2)).Rank, Is.EqualTo(RunRules.RecruitRankAtPartyLevel(run.Prep.Party.Level)));
        }

        [Test]
        public void WithAFullBenchEveryOfferIsRefusedAndStaysOffered()
        {
            RunState run = AtEliteReward();
            FillBench(run, Content);

            for (int i = 0; i < 3; i++)
            {
                Assert.That(run.TakeOffer(i), Is.EqualTo(RunResult.BenchFull));
            }

            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            Assert.That(OfferedCount(run), Is.EqualTo(3));
        }

        [Test]
        public void AFullBenchOfferCanBeTakenAfterASlotIsFreed()
        {
            RunState run = AtEliteReward();
            FillBench(run, Content);

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.BenchFull));
            run.Prep.SellUnit(RunTestSupport.Bench(7));

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void TheMerchantSellsCatchUpRankUnitsWithARankThreeFloorAtThreeTimesTheirPrice()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                RunState run = AtMerchant(seed);
                var classes = new List<UnitClass>(run.Prep.Classes);

                Assert.That(run.Offers.Count, Is.EqualTo(3), "seed " + seed);
                foreach (UnitOffer offer in run.Offers)
                {
                    Assert.That(classes, Does.Contain(offer.Entry.Class));
                    Assert.That(offer.Rank, Is.EqualTo(System.Math.Max(RunRules.MERCHANT_RANK, RunRules.RecruitRankAtPartyLevel(run.Prep.Party.Level))));
                    Assert.That(offer.Price, Is.EqualTo(3 * offer.Entry.Price));
                }
            }
        }

        [Test]
        public void BuyingFromTheMerchantPaysTheOfferPriceAndTheMerchantKeepsSelling()
        {
            RunState run = AtMerchant();
            UnitOffer offer = run.Offers[0];
            int gold = run.Prep.Gold;

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(gold - offer.Price));
            OwnedUnit unit = run.Prep.Roster.Get(RunTestSupport.Bench(0));
            Assert.That(unit.Entry, Is.SameAs(offer.Entry));
            Assert.That(unit.Rank, Is.EqualTo(System.Math.Max(RunRules.MERCHANT_RANK, RunRules.RecruitRankAtPartyLevel(run.Prep.Party.Level))));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Merchant));
            Assert.That(run.Offers[0], Is.Null);
            Assert.That(OfferedCount(run), Is.EqualTo(2));
        }

        [Test]
        public void ABoughtOfferCannotBeBoughtAgain()
        {
            RunState run = AtMerchant();
            run.TakeOffer(0);
            int gold = run.Prep.Gold;

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.AlreadyTaken));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void AnyNumberOfOffersCanBeBoughtWhileTheGoldAllowsAndThenTheMerchantIsLeft()
        {
            RunState run = AtMerchant();

            for (int i = 0; i < 3; i++)
            {
                Assert.That(run.TakeOffer(i), Is.EqualTo(RunResult.Ok), "offer " + i);
            }

            Assert.That(OfferedCount(run), Is.EqualTo(0));
            Assert.That(run.LeaveMerchant(), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.Offers, Is.Empty);
        }

        [Test]
        public void TheMerchantCanBeLeftWithoutBuyingAnything()
        {
            RunState run = AtMerchant();
            int gold = run.Prep.Gold;

            Assert.That(run.LeaveMerchant(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
            Assert.That(RunTestSupport.BenchCount(run.Prep), Is.EqualTo(0));
        }

        [Test]
        public void AnOfferTheGoldCannotPayForIsRefused()
        {
            RunState run = AtMerchant();
            run.Prep.SpendGold(run.Prep.Gold);

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.NotEnoughGold));

            Assert.That(run.Offers[0], Is.Not.Null);
            Assert.That(RunTestSupport.BenchCount(run.Prep), Is.EqualTo(0));
            Assert.That(run.Prep.Gold, Is.EqualTo(0));
        }

        [Test]
        public void AMerchantUnitCannotBeSoldForItsPurchasePriceOrMore()
        {
            RunState run = AtMerchant();
            UnitOffer offer = run.Offers[0];
            CatalogEntry entry = offer.Entry;
            int gold = run.Prep.Gold;

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok));
            run.Prep.SellUnit(RunTestSupport.Bench(0));

            Assert.That(run.Prep.Gold, Is.EqualTo(gold - RunRules.MerchantPrice(entry.Price) + UnitXp.SellPrice(entry.Price, offer.Rank)));
            Assert.That(run.Prep.Gold, Is.LessThan(gold));
        }


        [Test]
        public void WithAFullBenchAMerchantUnitIsRefused()
        {
            RunState run = AtMerchant();
            FillBench(run, Content);

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.BenchFull));
            Assert.That(run.Offers[0], Is.Not.Null);
        }

        private static int MostExpensiveOffer(RunState run)
        {
            int most = 0;
            foreach (UnitOffer offer in run.Offers)
            {
                most = System.Math.Max(most, offer.Entry.Price);
            }

            return most;
        }
    }
}
