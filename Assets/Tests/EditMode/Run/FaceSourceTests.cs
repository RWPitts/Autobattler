using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Where earned faces come from: elite and merchant face cards (Gilded ones with a picked class), the blacksmith's Gild and an event's face; all but the Gild go to the spare faces.</summary>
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

        private static string FacesText(DiceTray dice)
        {
            var faces = new List<string>();
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                faces.Add(dice.FaceOf(face).ToString());
            }

            return string.Join(" ", faces);
        }

        /// <summary>The run reloaded with its face cards turned into these kinds (same prices), so a test can pick the card it needs.</summary>
        private static RunState WithFaceCards(RunState run, params FaceKind[] kinds)
        {
            RunSaveData data = run.Save();
            for (int i = 0; i < kinds.Length; i++)
            {
                data.faceOffers[i].kind = kinds[i];
            }

            return RunState.Load(Content, data);
        }

        private static UnitClass NotARunClass(RunState run)
        {
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                if (!run.Prep.Classes.Contains((UnitClass)i))
                {
                    return (UnitClass)i;
                }
            }

            Assert.Fail("Every class is a run class.");
            return default;
        }

        [Test]
        public void AnEliteRewardShowsOneFreeFaceCardBesideItsGear()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                RunState run = AtEliteReward(StartWithoutLeader(Content, seed));

                Assert.That(run.FaceOffers.Count, Is.EqualTo(RunRules.ELITE_FACE_OFFERS), "seed " + seed);
                Assert.That(run.FaceOffers[0].Price, Is.EqualTo(0), "seed " + seed);
                Assert.That(OfferRoller.IsFaceCardKind(run.FaceOffers[0].Kind), Is.True, "seed " + seed);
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
        public void TakingAnEliteFaceCardAddsItsFaceToTheSparesAndEndsTheReward()
        {
            RunState run = WithFaceCards(AtEliteReward(), FaceKind.Echo);
            string faces = FacesText(run.Prep.Dice);
            int gold = run.Prep.Gold;

            Assert.That(run.TakeFaceOffer(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(FaceKind.Echo) }));
            Assert.That(FacesText(run.Prep.Dice), Is.EqualTo(faces), "the dice stay as they were");
            Assert.That(run.Prep.Gold, Is.EqualTo(gold));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick), "the first elite win opens the second boon pick");
            Assert.That(run.FaceOffers, Is.Empty);
            Assert.That(run.Prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void AGildedEliteCardCarriesTheClassThePlayerPicks()
        {
            RunState run = WithFaceCards(AtEliteReward(), FaceKind.Gilded);
            UnitClass unitClass = run.Prep.Classes[3];

            Assert.That(run.TakeFaceOffer(0), Is.EqualTo(RunResult.InvalidChoice), "a Gilded card needs a class");
            Assert.That(run.TakeFaceOffer(0, NotARunClass(run)), Is.EqualTo(RunResult.InvalidChoice), "one of the run's classes");
            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));

            Assert.That(run.TakeFaceOffer(0, unitClass), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(FaceKind.Gilded, unitClass) }));
            Assert.That(run.Phase, Is.Not.EqualTo(RunPhase.EliteReward));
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
                    Assert.That(OfferRoller.IsFaceCardKind(offer.Kind), Is.True, "seed " + seed);
                }

                Assert.That(run.Offers.Count, Is.EqualTo(RunRules.MERCHANT_MASTERWORK_PIECES + RunRules.MERCHANT_ABILITY_PIECES), "seed " + seed);
            }
        }

        [Test]
        public void AMerchantFaceIsPaidAtOnceAndTheMerchantStaysOpen()
        {
            RunState run = WithFaceCards(AtMerchant(RunRules.MERCHANT_FACE_PRICE), FaceKind.Wild, FaceKind.BigTraining);

            Assert.That(run.TakeFaceOffer(1), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(0));
            Assert.That(run.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(FaceKind.BigTraining) }));
            Assert.That(run.FaceOffers[1], Is.Null);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Merchant));
            Assert.That(run.TakeFaceOffer(1), Is.EqualTo(RunResult.AlreadyTaken));
            Assert.That(run.TakeFaceOffer(0), Is.EqualTo(RunResult.NotEnoughGold));
            Assert.That(run.TakeFaceOffer(5), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.Prep.Dice.SpareFaces.Count, Is.EqualTo(1));
            Assert.That(run.LeaveMerchant(), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void AGildedMerchantCardIsPaidOnlyOnceItsClassIsPicked()
        {
            RunState run = WithFaceCards(AtMerchant(RunRules.MERCHANT_FACE_PRICE), FaceKind.Gilded, FaceKind.Echo);

            Assert.That(run.TakeFaceOffer(0), Is.EqualTo(RunResult.InvalidChoice));
            Assert.That(run.Prep.Gold, Is.EqualTo(RunRules.MERCHANT_FACE_PRICE), "nothing is paid without a class");

            Assert.That(run.TakeFaceOffer(0, run.Prep.Classes[0]), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(0));
            Assert.That(run.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(FaceKind.Gilded, run.Prep.Classes[0]) }));
        }

        [Test]
        public void FaceCardsAreGildedWildEchoOrBigTrainingEquallyLikely()
        {
            RunState run = StartWithoutLeader(Content, 1);
            var roller = new OfferRoller(Content.Units, run.Prep.Classes, Content.Gear);
            var counts = new Dictionary<FaceKind, int>();
            foreach (FaceOffer offer in roller.FaceOffers(new SeededRandom(9), 4000, 0))
            {
                counts[offer.Kind] = counts.TryGetValue(offer.Kind, out int count) ? count + 1 : 1;
            }

            Assert.That(counts.Keys, Is.EquivalentTo(new[] { FaceKind.Gilded, FaceKind.Wild, FaceKind.Echo, FaceKind.BigTraining }));
            foreach (int count in counts.Values)
            {
                Assert.That(count, Is.InRange(850, 1150), "each kind about a quarter of 4000");
            }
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
            FaceTestSupport.SetFace(run.Prep.Dice, 0, DieFace.Of(FaceKind.Wild), run.Prep.Act);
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
        public void AnEventFaceChoiceAddsItsFaceToTheSparesWithItsOtherEffects()
        {
            RunState run = AtEvent(WildShrine());
            string faces = FacesText(run.Prep.Dice);
            int hearts = run.Hearts;

            Assert.That(run.CheckEventChoice(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(hearts - 3));
            Assert.That(run.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(FaceKind.Wild) }));
            Assert.That(FacesText(run.Prep.Dice), Is.EqualTo(faces));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop).Or.EqualTo(RunPhase.BoonPick));
        }

        [Test]
        public void AnEventGivesOnlyClasslessEarnedFacesAndAtMostOnePerChoice()
        {
            foreach (FaceKind refused in new[] { FaceKind.Class, FaceKind.Gilded, FaceKind.Gold, FaceKind.Gear, FaceKind.Training })
            {
                Assert.Throws<System.ArgumentOutOfRangeException>(() => EventEffect.Face(refused), refused.ToString());
            }

            Assert.Throws<System.ArgumentException>(() => RunTestContent.Choice("two", EventEffect.Face(FaceKind.Wild), EventEffect.Face(FaceKind.Echo)));
            Assert.That(RunTestContent.Choice("one", EventEffect.Face(FaceKind.BigTraining)).Face, Is.EqualTo(FaceKind.BigTraining));
            Assert.That(RunTestContent.Choice("none").Face, Is.Null);
        }

        [Test]
        public void FaceCardsAndSparesSurviveASaveAndLoad()
        {
            RunState run = WithFaceCards(AtMerchant(RunRules.MERCHANT_FACE_PRICE * 2), FaceKind.Gilded, FaceKind.Echo);
            Assert.That(run.TakeFaceOffer(1), Is.EqualTo(RunResult.Ok));

            RunState loaded = LoadFromJson(Content, Json(run));

            Assert.That(loaded.FaceOffers[0].Kind, Is.EqualTo(FaceKind.Gilded));
            Assert.That(loaded.FaceOffers[1], Is.Null);
            Assert.That(loaded.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(FaceKind.Echo) }));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
        }

        [TestCase(FaceKind.Class)]
        [TestCase(FaceKind.Gold)]
        [TestCase(FaceKind.Training)]
        public void ASavedFaceCardOfAKindNoCardHasIsRefused(FaceKind kind)
        {
            RunSaveData data = AtEliteReward().Save();
            data.faceOffers[0].kind = kind;

            Assert.Throws<RunSaveException>(() => RunState.Load(Content, data));
        }
    }
}
