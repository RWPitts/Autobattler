using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>What an elite win offers (a free pick of 3 units) and what the merchant sells (3 units at 2 stars for 3 times the price).</summary>
    public class RunRewardTests
    {
        /// <summary>Quiet events, so no event on the way to a stop hands the player a unit or changes lives.</summary>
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
        public void AnEliteWinOffersThreeFreeOneStarUnitsOfTheRunsClasses()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                RunState run = AtEliteReward(seed);
                var classes = new List<UnitClass>(run.Prep.Classes);

                Assert.That(run.Offers.Count, Is.EqualTo(3), "seed " + seed);
                foreach (UnitOffer offer in run.Offers)
                {
                    Assert.That(classes, Does.Contain(offer.Entry.Class), "seed " + seed);
                    Assert.That(offer.StarLevel, Is.EqualTo(1));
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
            Assert.That(unit.StarLevel, Is.EqualTo(1));
            Assert.That(unit.GoldSpent, Is.EqualTo(0));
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
        public void TheMergePreviewNamesTheStarTheOfferWouldMakeAndTakingItMerges()
        {
            RunState run = AtEliteReward();
            CatalogEntry entry = run.Offers[0].Entry;
            run.Prep.AcquireUnit(entry, 1, 0);
            run.Prep.AcquireUnit(entry, 1, 0);

            Assert.That(run.MergeStarIfTaken(0), Is.EqualTo(2));
            Assert.That(RunTestSupport.BenchCount(run.Prep), Is.EqualTo(2), "asking changes nothing");
            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok));

            Assert.That(RunTestSupport.BenchCount(run.Prep), Is.EqualTo(1));
            Assert.That(run.Prep.Roster.Get(RunTestSupport.Bench(0)).StarLevel, Is.EqualTo(2));
        }

        [Test]
        public void ACascadingMergeIsPreviewedAsThreeStars()
        {
            RunState run = AtEliteReward();
            CatalogEntry entry = run.Offers[0].Entry;
            run.Prep.AcquireUnit(entry, 1, 0);
            run.Prep.AcquireUnit(entry, 1, 0);
            run.Prep.AcquireUnit(entry, 2, 0);
            run.Prep.AcquireUnit(entry, 2, 0);

            Assert.That(run.MergeStarIfTaken(0), Is.EqualTo(3));
            run.TakeOffer(0);

            Assert.That(RunTestSupport.BenchCount(run.Prep), Is.EqualTo(1));
            Assert.That(run.Prep.Roster.Get(RunTestSupport.Bench(0)).StarLevel, Is.EqualTo(3));
        }

        [Test]
        public void ANonMergingOfferPreviewsAsZero()
        {
            RunState run = AtEliteReward();

            Assert.That(run.MergeStarIfTaken(0), Is.EqualTo(0));
            Assert.That(run.MergeStarIfTaken(-1), Is.EqualTo(0));
            Assert.That(run.MergeStarIfTaken(5), Is.EqualTo(0));
        }

        [Test]
        public void WithAFullBenchAnOfferNeedingASlotIsRefusedAndStaysOffered()
        {
            RunState run = AtEliteReward();
            FillBench(run, Content);

            for (int i = 0; i < 3; i++)
            {
                if (run.MergeStarIfTaken(i) == 0)
                {
                    Assert.That(run.TakeOffer(i), Is.EqualTo(RunResult.BenchFull));
                }
            }

            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            Assert.That(OfferedCount(run), Is.EqualTo(3));
        }

        [Test]
        public void WithAFullBenchAnOfferThatCompletesAMergeCanStillBeTaken()
        {
            RunState run = AtEliteReward();
            CatalogEntry entry = run.Offers[0].Entry;
            run.Prep.AcquireUnit(entry, 1, 0);
            run.Prep.AcquireUnit(entry, 1, 0);
            foreach (CatalogEntry other in Content.Units.Entries)
            {
                if (other != entry && run.Prep.Classes.Contains(other.Class) && run.Prep.Roster.HasFreeBenchSlot)
                {
                    run.Prep.AcquireUnit(other, 1, 0);
                }
            }

            Assert.That(run.Prep.Roster.HasFreeBenchSlot, Is.False);
            Assert.That(run.MergeStarIfTaken(0), Is.EqualTo(2));
            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void AFullBenchOfferCanBeTakenAfterASlotIsFreed()
        {
            RunState run = AtEliteReward();
            FillBench(run, Content);
            int index = 0;
            while (run.MergeStarIfTaken(index) != 0)
            {
                index++;
            }

            Assert.That(run.TakeOffer(index), Is.EqualTo(RunResult.BenchFull));
            run.Prep.SellUnit(RunTestSupport.Bench(7));

            Assert.That(run.TakeOffer(index), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void TheMerchantSellsThreeTwoStarUnitsAtThreeTimesTheirPrice()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                RunState run = AtMerchant(seed);
                var classes = new List<UnitClass>(run.Prep.Classes);

                Assert.That(run.Offers.Count, Is.EqualTo(3), "seed " + seed);
                foreach (UnitOffer offer in run.Offers)
                {
                    Assert.That(classes, Does.Contain(offer.Entry.Class));
                    Assert.That(offer.StarLevel, Is.EqualTo(2));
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
            Assert.That(unit.StarLevel, Is.EqualTo(2));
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
        public void AMerchantUnitThatCompletesAMergeIsPreviewedAndMerges()
        {
            RunState run = AtMerchant();
            CatalogEntry entry = run.Offers[0].Entry;
            run.Prep.AcquireUnit(entry, 2, 0);
            run.Prep.AcquireUnit(entry, 2, 0);

            Assert.That(run.MergeStarIfTaken(0), Is.EqualTo(3));
            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok));

            Assert.That(RunTestSupport.BenchCount(run.Prep), Is.EqualTo(1));
            OwnedUnit merged = run.Prep.Roster.Get(RunTestSupport.Bench(0));
            Assert.That(merged.StarLevel, Is.EqualTo(3));
            Assert.That(merged.GoldSpent, Is.EqualTo(RunRules.MerchantPrice(entry.Price)));
        }

        [Test]
        public void AMerchantUnitSellsForWhatItCost()
        {
            RunState run = AtMerchant();
            UnitOffer offer = run.Offers[0];
            int gold = run.Prep.Gold;
            run.TakeOffer(0);

            run.Prep.SellUnit(RunTestSupport.Bench(0));

            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
            Assert.That(offer.Price, Is.EqualTo(3 * offer.Entry.Price), "three copies' worth");
        }

        [Test]
        public void WithAFullBenchAMerchantUnitIsRefusedUnlessItMerges()
        {
            RunState run = AtMerchant();
            FillBench(run, Content);
            int index = 0;
            while (run.MergeStarIfTaken(index) != 0)
            {
                index++;
            }

            Assert.That(run.TakeOffer(index), Is.EqualTo(RunResult.BenchFull));
            Assert.That(run.Offers[index], Is.Not.Null);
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
