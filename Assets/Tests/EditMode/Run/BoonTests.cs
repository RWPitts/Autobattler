using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.LeaderBoonTestSupport;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>What each of the 12 boons changes.</summary>
    public class BoonTests
    {
        [Test]
        public void ReservesDrillGivesBenchUnitsXpAfterAWinOnly()
        {
            PrepState prep = PrepWithBoon(BoonKind.ReservesDrill);
            RecruitUnit(prep, UnitId(prep, 0));
            OwnedUnit benched = prep.Roster.Get(Bench(0));
            int before = benched.TotalXp;

            prep.CompleteFight(FightOutcome.Win);
            Assert.That(benched.TotalXp, Is.EqualTo(before + RunRules.RESERVES_DRILL_BENCH_XP));

            prep.CompleteFight(FightOutcome.Loss);
            Assert.That(benched.TotalXp, Is.EqualTo(before + RunRules.RESERVES_DRILL_BENCH_XP));

            PrepState plain = NewPrep();
            RecruitUnit(plain, UnitId(plain, 0));
            plain.CompleteFight(FightOutcome.Win);
            Assert.That(plain.Roster.Get(Bench(0)).TotalXp, Is.EqualTo(before));
        }

        [Test]
        public void MentorTrainingGivesEightXpPlusTheCopysXp()
        {
            PrepState prep = PrepWithBoon(BoonKind.Mentor);
            RecruitUnits(prep, UnitId(prep, 0), 2);
            int copyXp = prep.Roster.Get(Bench(1)).TotalXp;

            Assert.That(prep.CheckTrain(Bench(1), Bench(0), out TrainInfo info), Is.EqualTo(PrepResult.Ok));

            Assert.That(info.XpGained, Is.EqualTo(RunRules.MENTOR_TRAIN_XP + copyXp));
        }

        [Test]
        public void FieldMedicMakesTheFirstUnitToFallFree()
        {
            RunState run = StartWithBoon(BoonKind.FieldMedic);
            run.MoveTo(run.Choices[0]);
            Slot first = RunTestPlay.BoardSlot(0);
            Slot second = RunTestPlay.BoardSlot(1);
            RunTestPlay.PlaceUnit(run, first, 7);
            RunTestPlay.PlaceUnit(run, second, 1);

            Assert.That(run.ResolveFight(FightOutcome.Loss, new[] { first, second }), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - RunRules.HeartCost(1)));
        }

        [Test]
        public void FieldMedicKeepsTheFirstUnitToFallOutOfTheFallenStep()
        {
            RunState run = RunTestPlay.WithHearts(StartWithBoon(BoonKind.FieldMedic), Content, 0);
            run.MoveTo(run.Choices[0]);
            Slot first = RunTestPlay.BoardSlot(0);
            Slot second = RunTestPlay.BoardSlot(1);
            RunTestPlay.PlaceUnit(run, first, 4);
            RunTestPlay.PlaceUnit(run, second, 4);

            run.ResolveFight(FightOutcome.Win, new[] { second, first });

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fallen));
            Assert.That(run.Fallen.Count, Is.EqualTo(1));
            Assert.That(run.Fallen[0].Slot, Is.EqualTo(first));
            Assert.That(run.Prep.Roster.Get(second), Is.Not.Null);
        }

        [Test]
        public void BountyHunterElitesPayFourMoreGoldAndOfferFourCards()
        {
            RunState run = StartWithBoon(BoonKind.BountyHunter);
            MapStop elite = RunTestPlay.GoTo(run, StopType.Elite);
            int before = run.Prep.Gold;

            Assert.That(run.ResolveFight(FightOutcome.Win), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));
            Assert.That(run.Offers.Count, Is.EqualTo(RunRules.BOUNTY_HUNTER_OFFERS - RunRules.ELITE_FACE_OFFERS));
            Assert.That(run.FaceOffers.Count, Is.EqualTo(RunRules.ELITE_FACE_OFFERS));
            Assert.That(run.Prep.Gold, Is.EqualTo(before + RunRules.FightPay(elite.Id.Floor, FightOutcome.Win, 0) + RunRules.BOUNTY_HUNTER_GOLD));
        }

        [Test]
        public void LongRestGivesTwoDifferentCampChoices()
        {
            RunState run = StartWithBoon(BoonKind.LongRest);
            RunTestPlay.GoTo(run, StopType.Camp);
            int hearts = run.Hearts;

            Assert.That(run.CampRest(), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Camp));
            Assert.That(run.Hearts, Is.EqualTo(hearts + RunRules.CAMP_HEARTS));
            Assert.That(run.CampChoicesMade, Is.EqualTo(new[] { CampChoice.Rest }));
            Assert.That(run.CampRest(), Is.EqualTo(RunResult.InvalidChoice));

            Assert.That(run.CampTrain(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Phase, Is.Not.EqualTo(RunPhase.Camp));
            Assert.That(run.CampChoicesMade, Is.Empty);
        }

        [Test]
        public void LongRestCanLeaveAfterOneChoiceButNotBefore()
        {
            RunState run = StartWithBoon(BoonKind.LongRest);
            RunTestPlay.GoTo(run, StopType.Camp);

            Assert.That(run.LeaveCamp(), Is.EqualTo(RunResult.InvalidChoice));
            run.CampTrain();
            Assert.That(run.LeaveCamp(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Phase, Is.Not.EqualTo(RunPhase.Camp));
        }

        [Test]
        public void FieldForgeCombinesTwoNormalPiecesDuringPrep()
        {
            RunState run = StartWithBoon(BoonKind.FieldForge);
            run.MoveTo(run.Choices[0]);
            run.Prep.AddGear(new OwnedGear(RunTestContent.BLADE));
            run.Prep.AddGear(new OwnedGear(RunTestContent.MAIL));
            int gold = run.Prep.Gold;

            Assert.That(run.Combine(GearLocation.InArmory(0), GearLocation.InArmory(1)), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Armory.Pieces[0], Is.EqualTo(OwnedGear.Combined(RunTestContent.BLADE, RunTestContent.MAIL)));
            Assert.That(run.Prep.Gold, Is.EqualTo(gold - RunRules.COMBINE_COST));

            RunState plain = RunTestPlay.StartWithoutLeader(Content, 1);
            plain.MoveTo(plain.Choices[0]);
            plain.Prep.AddGear(new OwnedGear(RunTestContent.BLADE));
            plain.Prep.AddGear(new OwnedGear(RunTestContent.MAIL));
            Assert.That(plain.CheckCombine(GearLocation.InArmory(0), GearLocation.InArmory(1)), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void RetrainSwitchesAPromotedUnitsBranchOncePerPrep()
        {
            PrepState prep = PrepWithBoon(BoonKind.Retrain);
            prep.AcquireUnit(FindFace(prep, UnitId(prep, 0)), RunRules.PROMOTION_RANK, 0);
            prep.AcquireUnit(FindFace(prep, UnitId(prep, 1)), RunRules.PROMOTION_RANK, 0);
            prep.PromoteUnit(Bench(0), PromotionBranch.First);

            Assert.That(prep.RetrainUnit(Bench(1)), Is.EqualTo(PrepResult.NotRetrainable));
            Assert.That(prep.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PromotionBranch.Second));
            Assert.That(prep.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.RetrainUsed));

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PromotionBranch.First));
        }

        [Test]
        public void RetrainNeedsTheBoonAndItsUseIsSaved()
        {
            PrepState plain = NewPrep();
            plain.AcquireUnit(FindFace(plain, UnitId(plain, 0)), RunRules.PROMOTION_RANK, 0);
            plain.PromoteUnit(Bench(0), PromotionBranch.First);
            Assert.That(plain.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.NotRetrainable));

            PrepState prep = PrepWithBoon(BoonKind.Retrain);
            prep.AcquireUnit(FindFace(prep, UnitId(prep, 0)), RunRules.PROMOTION_RANK, 0);
            prep.PromoteUnit(Bench(0), PromotionBranch.First);
            prep.RetrainUnit(Bench(0));

            PrepState restored = PrepState.Restore(UniformCatalog(), prep.Save(), null, prep.Bonuses);
            Assert.That(restored.RetrainUsed, Is.True);
            Assert.That(restored.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.RetrainUsed));
        }

        [Test]
        public void QuickStudyMakesPartyXpCostThreeGold()
        {
            PrepState prep = PrepWithBoon(BoonKind.QuickStudy);
            int gold = prep.Gold;

            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(gold - RunRules.QUICK_STUDY_XP_COST));
            Assert.That(prep.Bonuses.XpCost, Is.EqualTo(RunRules.QUICK_STUDY_XP_COST));
        }

        [Test]
        public void WiderRanksHoldsOneMoreUnitOnTheBoard()
        {
            PrepState prep = PrepWithBoon(BoonKind.WiderRanks);
            int size = RunRules.BoardSize(1) + RunRules.WIDER_RANKS_BOARD_BONUS;
            FillBench(prep);
            for (int column = 0; column < size; column++)
            {
                MoveOk(prep, Bench(column), Board(column, 0));
            }

            Assert.That(prep.Party.BoardSize, Is.EqualTo(size));
            Assert.That(prep.MoveUnit(Bench(size), Board(size, 0)), Is.EqualTo(PrepResult.BoardFull));
        }

        [Test]
        public void VeteranRecruitsClaimOneRankHigher()
        {
            PrepState prep = NewPrep();
            int before = prep.ClaimRankAt(0);

            Take(prep.Bonuses, BoonKind.VeteranRecruits);

            Assert.That(prep.ClaimRankAt(0), Is.EqualTo(before + RunRules.VETERAN_RECRUITS_RANK_BONUS));
        }

        [Test]
        public void VeteranRecruitsRewardUnitsJoinOneRankHigher()
        {
            EventDefinition gift = RunTestContent.Event("gift", RunTestContent.Choice("take", EventEffect.RandomUnit(3)), RunTestContent.Choice("leave"));
            RunContent content = RunTestContent.Create(gift);
            RunState run = StartWithBoon(BoonKind.VeteranRecruits, content, 2);
            RunTestPlay.GoTo(run, StopType.Event);
            int usual = System.Math.Max(3, RunRules.RecruitRankAtPartyLevel(run.Prep.Party.Level));

            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(usual + RunRules.VETERAN_RECRUITS_RANK_BONUS));
        }

        [Test]
        public void OldGuardTakesAHeartOffUnitsOfRankFourAndUp()
        {
            var bonuses = new RunBonuses();
            Take(bonuses, BoonKind.OldGuard);

            Assert.That(bonuses.HeartCost(3), Is.EqualTo(RunRules.HeartCost(3)));
            Assert.That(bonuses.HeartCost(4), Is.EqualTo(RunRules.HeartCost(4) - 1));
            Assert.That(bonuses.HeartCost(9), Is.EqualTo(RunRules.HeartCost(9) - 1));
        }

        [Test]
        public void OldGuardFallsAndReleasesCostTheSameHearts()
        {
            RunState run = StartWithBoon(BoonKind.OldGuard);
            run.MoveTo(run.Choices[0]);
            Slot fallen = RunTestPlay.BoardSlot(0);
            RunTestPlay.PlaceUnit(run, fallen, 5);
            RunTestPlay.PlaceUnit(run, Bench(0), 5);

            run.ResolveFight(FightOutcome.Loss, new[] { fallen });
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS - 1));

            run.Prep.ReleaseUnit(Bench(0));
            Assert.That(run.Hearts, Is.EqualTo(RunRules.STARTING_HEARTS));
        }

        [Test]
        public void MasterworkStockSometimesStocksMasterworkPiecesAtTheNormalPrice()
        {
            var prep = new PrepState(UniformCatalog(), 1, RICH, RunTestContent.Gear());
            Take(prep.Bonuses, BoonKind.MasterworkStock);
            int masterwork = 0;
            int cards = 0;
            for (int reroll = 0; reroll < 200; reroll++)
            {
                prep.AddGold(RunRules.GEAR_REROLL_COST);
                prep.RerollGearShop();
                for (int i = 0; i < prep.GearShop.Size; i++)
                {
                    cards++;
                    if (prep.GearShop.CardAt(i).Value.Masterwork)
                    {
                        masterwork++;
                        Assert.That(prep.GearShop.PriceAt(i), Is.EqualTo(RunRules.NORMAL_GEAR_PRICE));
                    }
                }
            }

            Assert.That(masterwork, Is.InRange(cards / 10, cards * 3 / 10));
        }

        [Test]
        public void AShopMasterworkCostsTheNormalPriceAndGoesToTheArmory()
        {
            var prep = new PrepState(UniformCatalog(), 1, RICH, RunTestContent.Gear());
            Take(prep.Bonuses, BoonKind.MasterworkStock);
            int card = RerollUntilMasterwork(prep);
            OwnedGear piece = prep.GearShop.CardAt(card).Value;
            int gold = prep.Gold;

            Assert.That(prep.BuyGear(card), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(gold - RunRules.NORMAL_GEAR_PRICE));
            Assert.That(prep.Armory.Pieces, Does.Contain(piece));
        }

        [Test]
        public void WithoutMasterworkStockTheShopOnlyHasNormalPieces()
        {
            var prep = new PrepState(UniformCatalog(), 1, RICH, RunTestContent.Gear());
            for (int reroll = 0; reroll < 50; reroll++)
            {
                prep.RerollGearShop();
                for (int i = 0; i < prep.GearShop.Size; i++)
                {
                    Assert.That(prep.GearShop.CardAt(i).Value.Masterwork, Is.False);
                }
            }
        }

        [Test]
        public void QuartermasterSellsAShopMasterworkForHalfSoItMakesNoProfit()
        {
            RunState run = StartWithLeader(LeaderKind.Quartermaster);
            PrepState prep = run.Prep;
            Take(prep.Bonuses, BoonKind.MasterworkStock);
            prep.AddGold(100);
            int card = RerollUntilMasterwork(prep);
            int gold = prep.Gold;

            prep.BuyGear(card);
            Assert.That(prep.SellGear(prep.Armory.Pieces.Count - 1), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(gold - RunRules.NORMAL_GEAR_PRICE + RunRules.GearSellPrice(RunRules.MASTERWORK_GEAR_PRICE)));
            Assert.That(prep.Gold, Is.LessThanOrEqualTo(gold));
        }

        [Test]
        public void AMasterworkShopCardIsSavedAndRestored()
        {
            var prep = new PrepState(UniformCatalog(), 1, RICH, RunTestContent.Gear());
            Take(prep.Bonuses, BoonKind.MasterworkStock);
            int card = RerollUntilMasterwork(prep);

            PrepState restored = PrepState.Restore(UniformCatalog(), prep.Save(), RunTestContent.Gear(), prep.Bonuses);

            Assert.That(restored.GearShop.CardAt(card), Is.EqualTo(prep.GearShop.CardAt(card)));
            Assert.That(restored.GearShop.PriceAt(card), Is.EqualTo(RunRules.NORMAL_GEAR_PRICE));
        }

        /// <summary>Rerolls the gear shop until a card is a Masterwork piece, and returns its index.</summary>
        private static int RerollUntilMasterwork(PrepState prep)
        {
            for (int reroll = 0; reroll < 200; reroll++)
            {
                for (int i = 0; i < prep.GearShop.Size; i++)
                {
                    if (prep.GearShop.CardAt(i)?.Masterwork == true)
                    {
                        return i;
                    }
                }

                prep.AddGold(RunRules.GEAR_REROLL_COST);
                prep.RerollGearShop();
            }

            Assert.Fail("The shop never stocked a Masterwork piece.");
            return -1;
        }
    }
}
