using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Where special faces come from: elite and merchant face cards (take, place, cancel), the blacksmith's Gild, an event's face and the Gold and Gear limit on offers.</summary>
    public class FaceSourceTests
    {
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());

        private static RunState AtEliteReward(RunState run = null)
        {
            run = run ?? StartWithoutLeader(Content, 1);
            GoTo(run, StopType.Elite);
            run.ResolveFight(FightOutcome.Win);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            return run;
        }

        private static RunState AtMerchant(int gold)
        {
            RunState run = StartWithoutLeader(Content, 1);
            GoTo(run, StopType.Merchant);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Merchant));
            run.Prep.SpendGold(run.Prep.Gold);
            run.Prep.AddGold(gold);
            return run;
        }

        private static RunState AtBlacksmith(int gold)
        {
            RunState run = StartWithoutLeader(Content, 1);
            GoTo(run, StopType.Blacksmith);
            run = FaceTestSupport.WithEveryClassOnEveryDie(run, Content);
            run.Prep.SpendGold(run.Prep.Gold);
            run.Prep.AddGold(gold);
            return run;
        }

        private static EventDefinition WildShrine()
        {
            return RunTestContent.Event(
                "wild_shrine",
                RunTestContent.Choice("pay", EventEffect.Hearts(-3), EventEffect.Face(FaceKind.Wild)),
                RunTestContent.Choice("leave"));
        }

        private static RunState AtEvent(EventDefinition definition)
        {
            RunContent content = RunTestContent.Create(definition);
            RunState run = StartWithoutLeader(content, 2);
            GoTo(run, StopType.Event);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Event));
            return run;
        }

        /// <summary>The first tray face a face of this kind can go on.</summary>
        private static int PlaceableFace(RunState run, FaceKind kind)
        {
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                if (run.Prep.Dice.CanPlace(kind, face))
                {
                    return face;
                }
            }

            Assert.Fail("No face takes a " + kind + " face.");
            return -1;
        }

        private static string FacesText(DiceTray dice)
        {
            var faces = new List<string>();
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                faces.Add(dice.FaceOf(face).ToString());
            }

            return string.Join(" ", faces);
        }

        [Test]
        public void AnEliteRewardShowsOneFreeFaceCardBesideItsGear()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                RunState run = AtEliteReward(StartWithoutLeader(Content, seed));

                Assert.That(run.FaceOffers.Count, Is.EqualTo(RunRules.ELITE_FACE_OFFERS), "seed " + seed);
                Assert.That(run.FaceOffers[0].Price, Is.EqualTo(0), "seed " + seed);
                Assert.That(run.FaceOffers[0].Kind, Is.Not.EqualTo(FaceKind.Class), "seed " + seed);
                Assert.That(run.Offers.Count, Is.EqualTo(RunRules.OFFER_SIZE - RunRules.ELITE_FACE_OFFERS), "seed " + seed);
            }
        }

        [Test]
        public void BountyHunterAddsAGearCardNotAFaceCard()
        {
            RunState run = AtEliteReward(LeaderBoonTestSupport.StartWithBoon(BoonKind.BountyHunter));

            Assert.That(run.Offers.Count, Is.EqualTo(RunRules.BOUNTY_HUNTER_OFFERS - RunRules.ELITE_FACE_OFFERS));
            Assert.That(run.FaceOffers.Count, Is.EqualTo(RunRules.ELITE_FACE_OFFERS));
        }

        [Test]
        public void TakingAnEliteFaceCardWaitsForItsPlacementAndPlacingItEndsTheReward()
        {
            RunState run = AtEliteReward();
            FaceKind kind = run.FaceOffers[0].Kind;
            int gold = run.Prep.Gold;

            Assert.That(run.TakeFaceOffer(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.PlacingFace, Is.EqualTo(kind));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.FacePlacementOpen));
            Assert.That(run.SkipReward(), Is.EqualTo(RunResult.FacePlacementOpen));
            Assert.That(run.CheckPlaceFace(-1), Is.EqualTo(RunResult.InvalidChoice));

            int face = PlaceableFace(run, kind);
            Assert.That(run.PlaceFace(face), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.FaceOf(face).Kind, Is.EqualTo(kind));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
            Assert.That(run.PlacingFace, Is.Null);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick), "the first elite win opens the second boon pick");
            Assert.That(run.FaceOffers, Is.Empty);
            Assert.That(run.Prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void CancellingAPlacementReturnsToTheCardsWithNothingTaken()
        {
            RunState run = AtEliteReward();
            string faces = FacesText(run.Prep.Dice);
            Assert.That(run.TakeFaceOffer(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.CancelFacePlacement(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.PlacingFace, Is.Null);
            Assert.That(run.FaceOffers[0], Is.Not.Null);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            Assert.That(FacesText(run.Prep.Dice), Is.EqualTo(faces));
            Assert.That(run.CancelFacePlacement(), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.PlaceFace(0), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.TakeOffer(0), Is.EqualTo(RunResult.Ok), "a gear card can still be taken instead");
        }

        [Test]
        public void TheMerchantSellsTwoFaceCardsAtSixGold()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                RunState run = StartWithoutLeader(Content, seed);
                GoTo(run, StopType.Merchant);

                Assert.That(run.FaceOffers.Count, Is.EqualTo(RunRules.MERCHANT_FACE_OFFERS), "seed " + seed);
                foreach (FaceOffer offer in run.FaceOffers)
                {
                    Assert.That(offer.Price, Is.EqualTo(RunRules.MERCHANT_FACE_PRICE), "seed " + seed);
                }

                Assert.That(run.Offers.Count, Is.EqualTo(RunRules.MERCHANT_MASTERWORK_PIECES + RunRules.MERCHANT_ABILITY_PIECES), "seed " + seed);
            }
        }

        [Test]
        public void AMerchantFaceIsPaidWhenPlacedAndTheMerchantStaysOpen()
        {
            RunState run = AtMerchant(RunRules.MERCHANT_FACE_PRICE);
            FaceKind kind = run.FaceOffers[1].Kind;

            Assert.That(run.TakeFaceOffer(1), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Prep.Gold, Is.EqualTo(RunRules.MERCHANT_FACE_PRICE), "nothing is paid before the placement");
            Assert.That(run.LeaveMerchant(), Is.EqualTo(RunResult.FacePlacementOpen));
            Assert.That(run.PlaceFace(PlaceableFace(run, kind)), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(0));
            Assert.That(run.FaceOffers[1], Is.Null);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Merchant));
            Assert.That(run.TakeFaceOffer(1), Is.EqualTo(RunResult.AlreadyTaken));
            Assert.That(run.TakeFaceOffer(0), Is.EqualTo(RunResult.NotEnoughGold));
            Assert.That(run.LeaveMerchant(), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void CancellingAMerchantFacePaysNothing()
        {
            RunState run = AtMerchant(RunRules.MERCHANT_FACE_PRICE);
            Assert.That(run.TakeFaceOffer(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.CancelFacePlacement(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(RunRules.MERCHANT_FACE_PRICE));
            Assert.That(run.FaceOffers[0], Is.Not.Null);
            Assert.That(run.TakeFaceOffer(5), Is.EqualTo(RunResult.InvalidIndex));
        }

        [Test]
        public void OffersLeaveOutGoldAndGearWhenNoDieHasRoom()
        {
            RunState run = StartWithoutLeader(Content, 1);
            var roller = new OfferRoller(Content.Units, run.Prep.Classes, Content.Gear);
            var random = new SeededRandom(9);

            var kinds = new HashSet<FaceKind>();
            foreach (FaceOffer offer in roller.FaceOffers(run.Prep.Dice, random, 200, 0))
            {
                kinds.Add(offer.Kind);
            }

            Assert.That(kinds, Is.EquivalentTo(new[] { FaceKind.Gilded, FaceKind.Wild, FaceKind.Gold, FaceKind.Gear, FaceKind.Echo }));

            FaceTestSupport.FillGoldLimit(run.Prep.Dice, run.Prep.Act);
            kinds.Clear();
            foreach (FaceOffer offer in roller.FaceOffers(run.Prep.Dice, random, 200, 0))
            {
                kinds.Add(offer.Kind);
            }

            Assert.That(kinds, Is.EquivalentTo(new[] { FaceKind.Gilded, FaceKind.Wild, FaceKind.Echo }));
        }

        [Test]
        public void GildTurnsAPlainClassFaceIntoAGildedFaceOfItsClassForFiveGold()
        {
            RunState run = AtBlacksmith(RunRules.GILD_COST);
            UnitClass unitClass = run.Prep.Dice.FaceClass(4);

            Assert.That(run.Gild(4), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.FaceOf(4), Is.EqualTo(DieFace.Of(FaceKind.Gilded, unitClass)));
            Assert.That(run.Prep.Gold, Is.EqualTo(0));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Blacksmith));
        }

        [Test]
        public void GildIsRefusedOnASpecialFaceWithoutGoldOrAwayFromTheBlacksmith()
        {
            RunState run = AtBlacksmith(RunRules.GILD_COST * 2);
            run.Prep.Dice.Place(FaceKind.Wild, 0, run.Prep.Act);
            Assert.That(run.Gild(1), Is.EqualTo(RunResult.Ok));

            Assert.That(run.CheckGild(0), Is.EqualTo(RunResult.InvalidChoice), "a Wild face");
            Assert.That(run.CheckGild(1), Is.EqualTo(RunResult.InvalidChoice), "already Gilded");
            Assert.That(run.CheckGild(DiceTray.FACE_COUNT), Is.EqualTo(RunResult.InvalidChoice));
            run.Prep.SpendGold(1);
            Assert.That(run.Gild(2), Is.EqualTo(RunResult.NotEnoughGold));
            Assert.That(run.Prep.Dice.FaceOf(2).Kind, Is.EqualTo(FaceKind.Class));
            Assert.That(NewRun().CheckGild(2), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void AnEventFaceChoiceAppliesOnlyOnceItsFaceIsPlaced()
        {
            RunState run = AtEvent(WildShrine());
            int hearts = run.Hearts;

            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.PlacingFace, Is.EqualTo(FaceKind.Wild));
            Assert.That(run.Hearts, Is.EqualTo(hearts));
            Assert.That(run.ChooseEvent(1), Is.EqualTo(RunResult.FacePlacementOpen));

            Assert.That(run.CancelFacePlacement(), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Hearts, Is.EqualTo(hearts));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Event));

            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.PlaceFace(9), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(hearts - 3));
            Assert.That(run.Prep.Dice.FaceOf(9).Kind, Is.EqualTo(FaceKind.Wild));
            Assert.That(run.PlacingFace, Is.Null);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop).Or.EqualTo(RunPhase.BoonPick));
        }

        [Test]
        public void AnEventGoldFaceIsRefusedWhenNoDieHasRoom()
        {
            RunState run = AtEvent(RunTestContent.Event("vault", RunTestContent.Choice("gold", EventEffect.Face(FaceKind.Gold)), RunTestContent.Choice("leave")));
            FaceTestSupport.FillGoldLimit(run.Prep.Dice, run.Prep.Act);

            Assert.That(run.CheckEventChoice(0), Is.EqualTo(RunResult.InvalidChoice));
            Assert.That(run.CheckEventChoice(1), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void AnEventGivesOnlySpecialFacesAndAtMostOnePerChoice()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => EventEffect.Face(FaceKind.Class));
            Assert.Throws<System.ArgumentException>(() => RunTestContent.Choice("two", EventEffect.Face(FaceKind.Wild), EventEffect.Face(FaceKind.Echo)));
            Assert.That(RunTestContent.Choice("one", EventEffect.Face(FaceKind.Echo)).Face, Is.EqualTo(FaceKind.Echo));
            Assert.That(RunTestContent.Choice("none").Face, Is.Null);
        }

        [Test]
        public void AnOpenPlacementSurvivesASaveAndLoad()
        {
            RunState run = AtEliteReward();
            FaceKind kind = run.FaceOffers[0].Kind;
            Assert.That(run.TakeFaceOffer(0), Is.EqualTo(RunResult.Ok));

            RunState loaded = LoadFromJson(Content, Json(run));

            Assert.That(loaded.PlacingFace, Is.EqualTo(kind));
            Assert.That(loaded.FaceOffers[0].Kind, Is.EqualTo(kind));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
            Assert.That(loaded.PlaceFace(PlaceableFace(loaded, kind)), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void AnOpenEventPlacementSurvivesASaveAndLoad()
        {
            EventDefinition shrine = WildShrine();
            RunState run = AtEvent(shrine);
            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));

            RunState loaded = LoadFromJson(RunTestContent.Create(shrine), Json(run));

            Assert.That(loaded.PlacingFace, Is.EqualTo(FaceKind.Wild));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [Test]
        public void ASavedPlacementThatFitsNoCardIsRefused()
        {
            RunState run = AtEliteReward();
            RunSaveData data = run.Save();
            data.facePlacementOpen = true;
            data.facePlacementIndex = RunRules.ELITE_FACE_OFFERS;

            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }
    }
}
