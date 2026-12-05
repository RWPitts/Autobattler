using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>What an elite win offers (a free pick of 3 cards: 2 higher-end pieces of gear and a face card) and what the merchant sells (2 Masterwork and 2 ability pieces at their prices, beside its face cards).</summary>
    public class RunRewardTests
    {
        /// <summary>Quiet events, so no event on the way to a stop hands the player anything or changes hearts.</summary>
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());

        /// <summary>Walks to the nearest elite, wins its fight and stands at its reward.</summary>
        private static RunState AtEliteReward(int seed = 1, RunContent content = null)
        {
            RunState run = RunTestPlay.StartWithoutLeader(content ?? Content, seed);
            GoTo(run, StopType.Elite);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            run.ResolveFight(FightOutcome.Win);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            return run;
        }

        private static RunState AtMerchant(int seed = 1)
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, seed);
            GoTo(run, StopType.Merchant);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Merchant));
            run.Prep.AddGold(100);
            return run;
        }

        private static int OfferedCount(RunState run)
        {
            int count = 0;
            foreach (GearOffer offer in run.Offers)
            {
                count += offer == null ? 0 : 1;
            }

            return count;
        }

        private static int CountOfKind(RunState run, GearKind kind)
        {
            int count = 0;
            foreach (GearOffer offer in run.Offers)
            {
                count += offer.Entry.Kind == kind ? 1 : 0;
            }

            return count;
        }

        [Test]
        public void AnEliteWinOffersTwoDifferentFreeHigherEndPiecesBesideItsFaceCard()
        {
            const int gearCards = RunRules.OFFER_SIZE - RunRules.ELITE_FACE_OFFERS;
            for (int seed = 1; seed <= 30; seed++)
            {
                RunState run = AtEliteReward(seed);
                var pieces = new HashSet<OwnedGear>();

                Assert.That(run.Offers.Count, Is.EqualTo(gearCards), "seed " + seed);
                Assert.That(run.FaceOffers.Count, Is.EqualTo(RunRules.ELITE_FACE_OFFERS), "seed " + seed);
                foreach (GearOffer offer in run.Offers)
                {
                    Assert.That(offer.Entry.Kind, Is.Not.EqualTo(GearKind.Normal), "seed " + seed);
                    Assert.That(offer.Price, Is.EqualTo(0), "seed " + seed);
                    pieces.Add(offer.Piece);
                }

                Assert.That(pieces.Count, Is.EqualTo(gearCards), "seed " + seed);
                Assert.That(CountOfKind(run, GearKind.Masterwork), Is.GreaterThanOrEqualTo(1), "seed " + seed);
                Assert.That(CountOfKind(run, GearKind.Ability), Is.GreaterThanOrEqualTo(1), "seed " + seed);
            }
        }

        [Test]
        public void AnEliteOffersFewerPiecesWhenTheCatalogHasFewerHigherEndOnes()
        {
            var gear = new GearCatalog(new[]
            {
                new GearPiece(RunTestContent.BLADE, GearKind.Normal, new GearBuff(GearStat.AttackDamage, 10)),
                new GearPiece(RunTestContent.BLADE, GearKind.Masterwork, new GearBuff(GearStat.AttackDamage, 20)),
            });
            var content = new RunContent(RunTestContent.TieredUnits(), RunTestContent.Groups(), new EventCatalog(new[] { QuietEvent() }), gear);

            RunState run = AtEliteReward(1, content);

            Assert.That(run.Offers.Count, Is.EqualTo(1));
            Assert.That(CountOfKind(run, GearKind.Masterwork), Is.EqualTo(1));
        }

        [Test]
        public void TakingAnEliteOfferPutsThePieceInTheArmoryForFreeAndEndsTheReward()
        {
            RunState run = AtEliteReward();
            OwnedGear piece = run.Offers[1].Piece;
            int gold = run.Prep.Gold;

            Assert.That(run.TakeOffer(1), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { piece }));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick), "the first elite win opens the second boon pick");
            Assert.That(run.Offers, Is.Empty);
        }

        [Test]
        public void SkippingAnEliteRewardTakesNothing()
        {
            RunState run = AtEliteReward();

            Assert.That(run.SkipReward(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Armory.Pieces, Is.Empty);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick), "the first elite win opens the second boon pick");
            Assert.That(run.Offers, Is.Empty);
            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void OnlyAnEliteWinEarnsAReward()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            GoTo(run, StopType.Elite);
            PlaceUnit(run, BoardSlot(0));

            run.ResolveFight(FightOutcome.Loss);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep), "a loss is fought again");
            Assert.That(run.Offers, Is.Empty);
        }

        [Test]
        public void AnOrdinaryFightWinEarnsNoReward()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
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
        public void AFullBenchDoesNotStopTakingGear()
        {
            RunState run = AtEliteReward();
            FillBench(run, Content);

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Prep.Armory.Pieces.Count, Is.EqualTo(1));
        }

        [Test]
        public void TheMerchantSellsTwoMasterworkAndTwoAbilityPiecesAtTheirPrices()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                RunState run = AtMerchant(seed);

                Assert.That(run.Offers.Count, Is.EqualTo(RunRules.MERCHANT_MASTERWORK_PIECES + RunRules.MERCHANT_ABILITY_PIECES), "seed " + seed);
                Assert.That(CountOfKind(run, GearKind.Masterwork), Is.EqualTo(RunRules.MERCHANT_MASTERWORK_PIECES), "seed " + seed);
                Assert.That(CountOfKind(run, GearKind.Ability), Is.EqualTo(RunRules.MERCHANT_ABILITY_PIECES), "seed " + seed);
                foreach (GearOffer offer in run.Offers)
                {
                    Assert.That(offer.Price, Is.EqualTo(RunRules.GearPrice(offer.Entry.Kind)), "seed " + seed);
                }
            }
        }

        [Test]
        public void BuyingFromTheMerchantPaysThePricePutsThePieceInTheArmoryAndTheMerchantKeepsSelling()
        {
            RunState run = AtMerchant();
            GearOffer offer = run.Offers[0];
            int gold = run.Prep.Gold;

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(gold - offer.Price));
            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { offer.Piece }));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Merchant));
            Assert.That(run.Offers[0], Is.Null);
            Assert.That(OfferedCount(run), Is.EqualTo(run.Offers.Count - 1));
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

            for (int i = 0; i < run.Offers.Count; i++)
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
            Assert.That(run.Prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void AnOfferTheGoldCannotPayForIsRefused()
        {
            RunState run = AtMerchant();
            run.Prep.SpendGold(run.Prep.Gold);

            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.NotEnoughGold));

            Assert.That(run.Offers[0], Is.Not.Null);
            Assert.That(run.Prep.Armory.Pieces, Is.Empty);
            Assert.That(run.Prep.Gold, Is.EqualTo(0));
        }
    }
}
