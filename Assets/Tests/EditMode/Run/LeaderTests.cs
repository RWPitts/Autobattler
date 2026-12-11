using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.LeaderBoonTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>The leader pick at the start of a run and what each of the 6 leaders changes.</summary>
    public class LeaderTests
    {
        [Test]
        public void ARunStartsByOfferingThreeDifferentLeaders()
        {
            RunState run = RunState.Start(Content, 1);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.LeaderPick));
            Assert.That(run.LeaderOffers.Count, Is.EqualTo(RunRules.LEADER_OFFERS));
            Assert.That(run.LeaderOffers, Is.Unique);
            Assert.That(run.Prep.Bonuses.Leader, Is.Null);
            Assert.That(run.MoveTo(new StopId(1, 0)), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void ALeaderIsChosenOnceAndOnlyFromTheOffer()
        {
            RunState run = StartWithLeader(LeaderKind.Twinbinder);

            Assert.That(run.Prep.Bonuses.Leader, Is.EqualTo(LeaderKind.Twinbinder));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.LeaderOffers, Is.Empty);
            Assert.That(run.ChooseLeader(0), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(RunState.Start(Content, 1).ChooseLeader(RunRules.LEADER_OFFERS), Is.EqualTo(RunResult.InvalidIndex));
        }

        [Test]
        public void DrillmasterUnitsPickTheirBranchAtThreeAndUpgradeAtTwelve()
        {
            RunState run = StartWithLeader(LeaderKind.Drillmaster);
            OwnedUnit recruit = RunTestPlay.PlaceUnit(run, Slot.Bench(0), RunRules.DrillmasterPickLevel(PromotionPick.Branch));
            OwnedUnit veteran = RunTestPlay.PlaceUnit(run, Slot.Bench(1), RunRules.DrillmasterPickLevel(PromotionPick.Upgrade));

            Assert.That(recruit.CanPromote, Is.True);
            Assert.That(run.Prep.PromoteUnit(Slot.Bench(0), PickOption.First), Is.EqualTo(PrepResult.Ok));
            Assert.That(recruit.CanPromote, Is.False, "the upgrade waits for level 12");
            Assert.That(run.Prep.PromoteUnit(Slot.Bench(1), PickOption.Second), Is.EqualTo(PrepResult.Ok));
            Assert.That(veteran.NextPick, Is.EqualTo(PromotionPick.Upgrade));
            Assert.That(run.Prep.PromoteUnit(Slot.Bench(1), PickOption.First), Is.EqualTo(PrepResult.Ok));
            Assert.That(veteran.Form, Is.EqualTo(new MoveForm(PickOption.Second, PickOption.First)));

            RunState plain = RunTestPlay.StartWithoutLeader(Content, 1);
            Assert.That(RunTestPlay.PlaceUnit(plain, Slot.Bench(0), RunRules.DrillmasterPickLevel(PromotionPick.Branch)).CanPromote, Is.False);
        }

        [Test]
        public void ADrillmasterSaveKeepsABranchPickedAtRankThree()
        {
            RunState run = StartWithLeader(LeaderKind.Drillmaster);
            RunTestPlay.PlaceUnit(run, Slot.Bench(0), 3);
            run.Prep.PromoteUnit(Slot.Bench(0), PickOption.First);

            RunState loaded = RunTestPlay.LoadFromJson(Content, RunTestPlay.Json(run));

            Assert.That(loaded.Prep.Roster.Get(Slot.Bench(0)).Branch, Is.EqualTo(PickOption.First));
            Assert.That(RunTestPlay.Json(loaded), Is.EqualTo(RunTestPlay.Json(run)));
        }

        [Test]
        public void CaptainOffersThreeTierTwoUnitsOfDifferentRunClassesAndGivesOneAtRankThree()
        {
            RunState run = StartWithLeader(LeaderKind.Captain);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.LeaderPick));
            Assert.That(run.CaptainOffers.Count, Is.EqualTo(RunRules.CAPTAIN_OFFERS));
            var classes = new List<UnitClass>();
            foreach (CatalogEntry offer in run.CaptainOffers)
            {
                Assert.That(offer.Tier, Is.EqualTo(RunRules.CAPTAIN_UNIT_TIER));
                Assert.That(run.Prep.Classes, Does.Contain(offer.Class));
                classes.Add(offer.Class);
            }

            Assert.That(classes, Is.Unique);
            Assert.That(run.ChooseCaptainUnit(RunRules.CAPTAIN_OFFERS), Is.EqualTo(RunResult.InvalidIndex));

            CatalogEntry picked = run.CaptainOffers[1];
            Assert.That(run.ChooseCaptainUnit(1), Is.EqualTo(RunResult.Ok));

            OwnedUnit unit = run.Prep.Roster.Get(Slot.Bench(0));
            Assert.That(unit.Entry, Is.SameAs(picked));
            Assert.That(unit.Rank, Is.EqualTo(RunRules.CAPTAIN_UNIT_RANK));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.CaptainOffers, Is.Empty);
        }

        [Test]
        public void BannerBearerCarvesOneFaceOnEachDieAndThrowsTheFirstPrepAgain()
        {
            RunState run = StartWithLeader(LeaderKind.BannerBearer);
            UnitClass unitClass = run.Prep.Classes[2];
            int[] faces = FirstFacesNotOf(run, unitClass);

            Assert.That(run.IsBannerCarvePending, Is.True);
            Assert.That(run.CanBannerCarve(unitClass), Is.True);
            Assert.That(run.BannerCarve(unitClass, new[] { faces[0], faces[0], faces[2] }), Is.EqualTo(RunResult.InvalidChoice));
            Assert.That(run.BannerCarve(unitClass, new[] { faces[0], faces[1] }), Is.EqualTo(RunResult.InvalidChoice));

            Assert.That(run.BannerCarve(unitClass, faces), Is.EqualTo(RunResult.Ok));

            foreach (int face in faces)
            {
                Assert.That(run.Prep.Dice.FaceClass(face), Is.EqualTo(unitClass));
            }

            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.IsBannerCarvePending, Is.False);
            Assert.That(run.Prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));
            Assert.That(run.Prep.Dice.Shows(0), Is.True);
        }

        [Test]
        public void TwinbinderPairsClaimTwoRanksUpAndTriplesStayAtOne()
        {
            RunBonuses bonuses = StartWithLeader(LeaderKind.Twinbinder).Prep.Bonuses;
            PrepState pair = PrepWithFaces(bonuses, 0, 0, 1);
            PrepState triple = PrepWithFaces(bonuses, 0, 0, 0);
            int recruitRank = RunRules.ActStartingLevel(1);

            Assert.That(pair.ClaimRankAt(0), Is.EqualTo(recruitRank + RunRules.TWINBINDER_PAIR_RANK_BONUS));
            Assert.That(pair.ClaimRankAt(2), Is.EqualTo(recruitRank));
            Assert.That(triple.ClaimRankAt(0), Is.EqualTo(recruitRank + RunRules.DICE_COMBO_RANK_BONUS));
            Assert.That(PrepWithFaces(new RunBonuses(), 0, 0, 1).ClaimRankAt(0), Is.EqualTo(recruitRank + RunRules.DICE_COMBO_RANK_BONUS));
        }

        [Test]
        public void QuartermasterShowsFiveShopPiecesAndSellsNormalAndCombinedPiecesForFullPrice()
        {
            RunState run = StartWithLeader(LeaderKind.Quartermaster);
            PrepState prep = run.Prep;

            Assert.That(prep.GearShop.Size, Is.EqualTo(RunRules.QUARTERMASTER_GEAR_SHOP_SIZE));
            for (int i = 0; i < prep.GearShop.Size; i++)
            {
                Assert.That(prep.GearShop.CardAt(i), Is.Not.Null);
            }

            Assert.That(SellGain(prep, new OwnedGear(RunTestContent.BLADE)), Is.EqualTo(RunRules.NORMAL_GEAR_PRICE));
            Assert.That(SellGain(prep, OwnedGear.Combined(RunTestContent.BLADE, RunTestContent.MAIL)), Is.EqualTo(2 * RunRules.NORMAL_GEAR_PRICE));
            Assert.That(SellGain(prep, new OwnedGear(RunTestContent.BLADE, true)), Is.EqualTo(RunRules.GearSellPrice(RunRules.MASTERWORK_GEAR_PRICE)));
            Assert.That(SellGain(prep, new OwnedGear(RunTestContent.CHARM)), Is.EqualTo(RunRules.GearSellPrice(RunRules.ABILITY_GEAR_PRICE)));

            RunState plain = RunTestPlay.StartWithoutLeader(Content, 1);
            Assert.That(plain.Prep.GearShop.Size, Is.EqualTo(RunRules.GEAR_SHOP_SIZE));
            Assert.That(SellGain(plain.Prep, new OwnedGear(RunTestContent.BLADE)), Is.EqualTo(RunRules.GearSellPrice(RunRules.NORMAL_GEAR_PRICE)));
        }

        [TestCase(25, 2)]
        [TestCase(45, 3)]
        [TestCase(9, 0)]
        public void TreasurerPaysOneGoldPerTenHeldBeforeTheWinUpToThree(int goldHeld, int savings)
        {
            RunState run = StartWithLeader(LeaderKind.Treasurer);
            run.MoveTo(run.Choices[0]);
            SetGold(run.Prep, goldHeld);

            Assert.That(run.ResolveFight(FightOutcome.Win), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(goldHeld + RunRules.FightPay(1, FightOutcome.Win, 0) + savings));
        }

        [Test]
        public void TreasurerPaysNothingForALoss()
        {
            RunState run = StartWithLeader(LeaderKind.Treasurer);
            run.MoveTo(run.Choices[0]);
            SetGold(run.Prep, 30);

            run.ResolveFight(FightOutcome.Loss);

            Assert.That(run.Prep.Gold, Is.EqualTo(30));
        }

        /// <summary>The first face on each die that is not of this class.</summary>
        private static int[] FirstFacesNotOf(RunState run, UnitClass unitClass)
        {
            var faces = new int[RunRules.DICE_COUNT];
            for (int die = 0; die < faces.Length; die++)
            {
                int face = die * RunRules.DIE_FACES;
                while (run.Prep.Dice.FaceClass(face) == unitClass)
                {
                    face++;
                }

                faces[die] = face;
            }

            return faces;
        }

        /// <summary>A first prep following these bonuses whose dice each show one rotation class (by index) on every face, freshly thrown.</summary>
        private static PrepState PrepWithFaces(RunBonuses bonuses, int die0, int die1, int die2)
        {
            PrepSaveData data = new PrepState(RunTestSupport.TieredCatalog(), 3, RunTestSupport.RICH).Save();
            int[] dieClasses = { die0, die1, die2 };
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                data.diceFaces[face] = data.classes[dieClasses[face / RunRules.DIE_FACES]];
                data.diceFaceKinds[face] = (int)FaceKind.Class;
            }

            data.throwCards = new[] { string.Empty, string.Empty, string.Empty };
            data.throwFaces = new int[RunRules.DICE_COUNT];
            PrepState prep = PrepState.Restore(RunTestSupport.TieredCatalog(), data, null, bonuses);
            prep.Dice.Throw(prep.Act);
            return prep;
        }

        /// <summary>The gold selling this piece from the Armory gives.</summary>
        private static int SellGain(PrepState prep, OwnedGear piece)
        {
            prep.AddGear(piece);
            int before = prep.Gold;
            Assert.That(prep.SellGear(prep.Armory.Pieces.Count - 1), Is.EqualTo(PrepResult.Ok));
            return prep.Gold - before;
        }

        private static void SetGold(PrepState prep, int gold)
        {
            if (gold > prep.Gold)
            {
                prep.AddGold(gold - prep.Gold);
            }
            else
            {
                prep.SpendGold(prep.Gold - gold);
            }
        }
    }
}
