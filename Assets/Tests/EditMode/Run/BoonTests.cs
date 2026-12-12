using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.FaceTestSupport;
using static Autobattler.Run.Tests.LeaderBoonTestSupport;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>What each of the 17 boons changes.</summary>
    public class BoonTests
    {
        private static int RecruitRank(PrepState prep)
        {
            return RunRules.ActStartingLevel(prep.Act);
        }

        [Test]
        public void ReservesDrillGivesBenchUnitsXpAfterAWinOnly()
        {
            PrepState prep = PrepWithBoon(BoonKind.ReservesDrill);
            RecruitUnit(prep, UnitId(prep, 0));
            OwnedUnit benched = prep.Roster.Get(Bench(0));
            int before = benched.TotalXp;

            int drill = RunRules.RESERVES_DRILL_BENCH_XP * RunRules.ActXpScale(prep.Act);
            prep.CompleteFight(FightOutcome.Win);
            Assert.That(benched.TotalXp, Is.EqualTo(before + drill));

            prep.CompleteFight(FightOutcome.Loss);
            Assert.That(benched.TotalXp, Is.EqualTo(before + drill));

            PrepState plain = NewPrep();
            RecruitUnit(plain, UnitId(plain, 0));
            plain.CompleteFight(FightOutcome.Win);
            Assert.That(plain.Roster.Get(Bench(0)).TotalXp, Is.EqualTo(before));
        }

        [Test]
        public void MentorTrainingGivesTwiceTheTrainingXpPlusTheCopysEarnedXp()
        {
            PrepState prep = PrepWithBoon(BoonKind.Mentor);
            RecruitUnits(prep, UnitId(prep, 0), 2);
            int copyXp = prep.Roster.Get(Bench(1)).EarnedXp;

            Assert.That(prep.CheckTrain(Bench(1), Bench(0), out TrainInfo info), Is.EqualTo(PrepResult.Ok));

            Assert.That(RunRules.MENTOR_TRAIN_XP, Is.EqualTo(2 * RunRules.TRAIN_XP));
            Assert.That(info.XpGained, Is.EqualTo(RunRules.MENTOR_TRAIN_XP * RunRules.ActXpScale(prep.Act) + copyXp));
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

            Assert.That(run.CampClassFace(run.Prep.Classes[0]), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Phase, Is.Not.EqualTo(RunPhase.Camp));
            Assert.That(run.CampChoicesMade, Is.Empty);
        }

        [Test]
        public void LongRestCanLeaveAfterOneChoiceButNotBefore()
        {
            RunState run = StartWithBoon(BoonKind.LongRest);
            RunTestPlay.GoTo(run, StopType.Camp);

            Assert.That(run.LeaveCamp(), Is.EqualTo(RunResult.InvalidChoice));
            run.CampRest();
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
            prep.AcquireUnit(FindFace(prep, UnitId(prep, 0)), RunRules.PickLevel(PromotionPick.Branch), 0);
            prep.AcquireUnit(FindFace(prep, UnitId(prep, 1)), RunRules.PickLevel(PromotionPick.Branch), 0);
            prep.PromoteUnit(Bench(0), PickOption.First);

            Assert.That(prep.RetrainUnit(Bench(1)), Is.EqualTo(PrepResult.NotRetrainable));
            Assert.That(prep.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.Second));
            Assert.That(prep.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.RetrainUsed));

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Roster.Get(Bench(0)).Branch, Is.EqualTo(PickOption.First));
        }

        [Test]
        public void RetrainNeedsTheBoonAndItsUseIsSaved()
        {
            PrepState plain = NewPrep();
            plain.AcquireUnit(FindFace(plain, UnitId(plain, 0)), RunRules.PickLevel(PromotionPick.Branch), 0);
            plain.PromoteUnit(Bench(0), PickOption.First);
            Assert.That(plain.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.NotRetrainable));

            PrepState prep = PrepWithBoon(BoonKind.Retrain);
            prep.AcquireUnit(FindFace(prep, UnitId(prep, 0)), RunRules.PickLevel(PromotionPick.Branch), 0);
            prep.PromoteUnit(Bench(0), PickOption.First);
            prep.RetrainUnit(Bench(0));

            PrepState restored = PrepState.Restore(UniformCatalog(), prep.Save(), null, prep.Bonuses);
            Assert.That(restored.RetrainUsed, Is.True);
            Assert.That(restored.RetrainUnit(Bench(0)), Is.EqualTo(PrepResult.RetrainUsed));
        }

        [Test]
        public void WiderRanksHoldsOneMoreUnitOnTheBoard()
        {
            PrepState prep = PrepWithBoon(BoonKind.WiderRanks);
            int size = RunRules.ActBoardSize(RunRules.CURRENT_ACT) + RunRules.WIDER_RANKS_BOARD_BONUS;
            FillBench(prep);
            for (int column = 0; column < size; column++)
            {
                MoveOk(prep, Bench(column), Board(column, 0));
            }

            Assert.That(prep.BoardSize, Is.EqualTo(size));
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
            int usual = System.Math.Max(3, RunRules.ActStartingLevel(run.Prep.Act));

            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Roster.Get(Bench(0)).Rank, Is.EqualTo(usual + RunRules.VETERAN_RECRUITS_RANK_BONUS));
        }

        [Test]
        public void OldGuardTakesAHeartOffUnitsOfLevelTenAndUp()
        {
            var bonuses = new RunBonuses();
            Take(bonuses, BoonKind.OldGuard);

            Assert.That(bonuses.HeartCost(9), Is.EqualTo(RunRules.HeartCost(9)));
            Assert.That(bonuses.HeartCost(10), Is.EqualTo(RunRules.HeartCost(10) - 1));
            Assert.That(bonuses.HeartCost(27), Is.EqualTo(RunRules.HeartCost(27) - 1));
        }

        [Test]
        public void OldGuardFallsAndReleasesCostTheSameHearts()
        {
            RunState run = StartWithBoon(BoonKind.OldGuard);
            run.MoveTo(run.Choices[0]);
            Slot fallen = RunTestPlay.BoardSlot(0);
            RunTestPlay.PlaceUnit(run, fallen, RunRules.OLD_GUARD_FIRST_RANK);
            RunTestPlay.PlaceUnit(run, Bench(0), RunRules.OLD_GUARD_FIRST_RANK);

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

        [Test]
        public void LoadedDiceMakesTheFirstRethrowOfEachPrepFreeThenThePriceClimbsFromTwo()
        {
            PrepState prep = PrepWithBoon(BoonKind.LoadedDice);
            int gold = prep.Gold;

            Assert.That(prep.RethrowCost, Is.EqualTo(0));
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Gold, Is.EqualTo(gold));

            Assert.That(prep.RethrowCost, Is.EqualTo(2));
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Gold, Is.EqualTo(gold - 2));
            Assert.That(prep.RethrowCost, Is.EqualTo(3));
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Gold, Is.EqualTo(gold - 5));

            prep.CompleteFight(FightOutcome.Win);
            Assert.That(prep.RethrowCost, Is.EqualTo(0));

            prep.Rethrow();
            prep.CompleteLostTry();
            Assert.That(prep.RethrowsThisPrep, Is.EqualTo(0));
            Assert.That(prep.RethrowCost, Is.EqualTo(0));
        }

        [Test]
        public void WithoutLoadedDiceEveryRethrowCostsGold()
        {
            PrepState prep = NewPrep();

            Assert.That(prep.RethrowCost, Is.EqualTo(RunRules.RETHROW_COST));
            prep.Rethrow();
            Assert.That(prep.Gold, Is.EqualTo(RICH - RunRules.RETHROW_COST));
        }

        [Test]
        public void LoadedDiceFreeRethrowNeedsNoGold()
        {
            PrepState prep = new PrepState(UniformCatalog(), 1, 0);
            Take(prep.Bonuses, BoonKind.LoadedDice);

            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Rethrow(), Is.EqualTo(PrepResult.NotEnoughGold));
        }

        [Test]
        public void LuckyPairsPaysTwoGoldForADieOfAPair()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(1));
            Take(prep.Bonuses, BoonKind.LuckyPairs);
            int gold = prep.Gold;

            Assert.That(prep.Dice.ComboAt(0), Is.EqualTo(DiceCombo.Pair));
            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(gold + RunRules.LUCKY_PAIRS_GOLD));
            Assert.That(prep.Roster.Get(Bench(0)), Is.Not.Null);
        }

        [Test]
        public void LuckyPairsPaysNothingForATripleOrALoneDie()
        {
            PrepState triple = PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(0));
            Take(triple.Bonuses, BoonKind.LuckyPairs);
            int gold = triple.Gold;
            triple.ClaimFace(0);
            Assert.That(triple.Gold, Is.EqualTo(gold));

            PrepState alone = PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(1));
            Take(alone.Bonuses, BoonKind.LuckyPairs);
            alone.ClaimFace(2);
            Assert.That(alone.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void WithoutLuckyPairsAPairPaysNoGold()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(0), ClassFace(1));
            int gold = prep.Gold;

            prep.ClaimFace(0);

            Assert.That(prep.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void LuckyPairsStacksWithAGoldPair()
        {
            PrepState prep = PrepWithDice(Face(FaceKind.Gold), Face(FaceKind.Gold), ClassFace(0));
            Take(prep.Bonuses, BoonKind.LuckyPairs);
            int gold = prep.Gold;

            prep.ClaimFace(1);

            Assert.That(prep.Gold, Is.EqualTo(gold + RunRules.GOLD_FACE_GOLD + RunRules.GOLD_FACE_COMBO_GOLD + RunRules.LUCKY_PAIRS_GOLD));
        }

        [Test]
        public void SteadyHandGivesAHeldClassDieABonusLevelEachRethrowUpToTheCap()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            Take(prep.Bonuses, BoonKind.SteadyHand);
            CatalogEntry held = prep.Dice.CardAt(0);
            Assert.That(prep.BonusLevelsAt(0), Is.EqualTo(0));
            Assert.That(prep.ToggleLock(0), Is.EqualTo(PrepResult.Ok));

            prep.Rethrow();
            Assert.That(prep.BonusLevelsAt(0), Is.EqualTo(RunRules.STEADY_HAND_BONUS_PER_RETHROW));
            Assert.That(prep.ClaimRankAt(0), Is.EqualTo(RecruitRank(prep) + RunRules.STEADY_HAND_BONUS_PER_RETHROW));

            prep.Rethrow();
            Assert.That(prep.BonusLevelsAt(0), Is.EqualTo(RunRules.STEADY_HAND_MAX_BONUS_LEVELS));

            prep.Rethrow();
            Assert.That(prep.BonusLevelsAt(0), Is.EqualTo(RunRules.STEADY_HAND_MAX_BONUS_LEVELS), "the cap holds");
            Assert.That(prep.Dice.CardAt(0), Is.SameAs(held), "the unit never changes");
        }

        [Test]
        public void SteadyHandsBonusIsKeptByTheClaimInBothForms()
        {
            PrepState fielded = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            Take(fielded.Bonuses, BoonKind.SteadyHand);
            fielded.ToggleLock(0);
            fielded.Rethrow();
            fielded.Rethrow();

            Assert.That(fielded.ClaimFace(0), Is.EqualTo(PrepResult.Ok));
            OwnedUnit unit = fielded.Roster.Get(Bench(0));
            Assert.That(unit.BonusLevels, Is.EqualTo(RunRules.STEADY_HAND_MAX_BONUS_LEVELS));
            Assert.That(unit.Rank, Is.EqualTo(RecruitRank(fielded) + RunRules.STEADY_HAND_MAX_BONUS_LEVELS));
            Assert.That(fielded.Dice.SteadyLevelsAt(0), Is.EqualTo(0), "the next throw starts clean");
        }

        [Test]
        public void SteadyHandsBonusResetsWhenTheDieIsThrownAgain()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            Take(prep.Bonuses, BoonKind.SteadyHand);
            prep.ToggleLock(0);
            prep.Rethrow();
            Assert.That(prep.Dice.SteadyLevelsAt(0), Is.EqualTo(1));

            prep.ToggleLock(0);
            prep.Rethrow();

            Assert.That(prep.Dice.SteadyLevelsAt(0), Is.EqualTo(0));
            Assert.That(prep.BonusLevelsAt(0), Is.EqualTo(0));
        }

        [Test]
        public void WithoutSteadyHandAHeldDieKeepsItsUnit()
        {
            PrepState prep = PrepWithDice(ClassFace(0), ClassFace(1), ClassFace(2));
            prep.ToggleLock(0);
            CatalogEntry held = prep.Dice.CardAt(0);

            prep.Rethrow();

            Assert.That(prep.Dice.CardAt(0), Is.SameAs(held));
        }

        [TestCase(FaceKind.Gold)]
        [TestCase(FaceKind.Gear)]
        public void SteadyHandLeavesHeldEchoGoldAndGearDice(FaceKind kind)
        {
            PrepState prep = PrepWithDice(Face(kind), Face(FaceKind.Echo), ClassFace(0));
            Take(prep.Bonuses, BoonKind.SteadyHand);
            prep.ToggleLock(0);
            prep.ToggleLock(1);
            CatalogEntry echo = prep.Dice.CardAt(1);

            prep.Rethrow();

            Assert.That(prep.Dice.ThrownFace(0).Kind, Is.EqualTo(kind));
            Assert.That(prep.Dice.CardAt(0), Is.Null);
            Assert.That(prep.Dice.CardAt(1), Is.SameAs(echo));
            Assert.That(prep.Dice.SteadyLevelsAt(0), Is.EqualTo(0));
            Assert.That(prep.Dice.SteadyLevelsAt(1), Is.EqualTo(0));
        }

        [Test]
        public void SteadyHandKeepsItsLevelsWhenARethrowMakesATriple()
        {
            var faces = new DieFace[DiceTray.FACE_COUNT];
            for (int face = 0; face < faces.Length; face++)
            {
                bool isOddFace = face >= 2 * RunRules.DIE_FACES && face % RunRules.DIE_FACES >= RunRules.DIE_FACES / 2;
                faces[face] = ClassFace(isOddFace ? 1 : 0);
            }

            for (int warmUp = 0; warmUp < 200; warmUp++)
            {
                PrepState prep = PrepWithFaces(faces);
                Take(prep.Bonuses, BoonKind.SteadyHand);
                for (int i = 0; i < warmUp; i++)
                {
                    prep.Dice.Throw(prep.Act);
                }

                if (prep.Dice.IsTriple)
                {
                    continue;
                }

                prep.ToggleLock(0);
                prep.ToggleLock(1);
                prep.Rethrow();
                if (!prep.Dice.IsTriple)
                {
                    continue;
                }

                Assert.That(prep.Dice.IsLocked(0) || prep.Dice.IsLocked(1), Is.False, "the triple lets go of the holds");
                Assert.That(prep.BonusLevelsAt(0), Is.EqualTo(RunRules.TRIPLE_BONUS_LEVELS + RunRules.STEADY_HAND_BONUS_PER_RETHROW));
                Assert.That(prep.BonusLevelsAt(1), Is.EqualTo(RunRules.TRIPLE_BONUS_LEVELS + RunRules.STEADY_HAND_BONUS_PER_RETHROW));
                Assert.That(prep.BonusLevelsAt(2), Is.EqualTo(RunRules.TRIPLE_BONUS_LEVELS), "the die that was thrown has none");
                return;
            }

            Assert.Fail("No rethrow came out a triple.");
        }

        [Test]
        public void ExtraRollGivesEveryPrepAfterTheFirstFourRolls()
        {
            PrepState prep = PrepWithBoon(BoonKind.ExtraRoll);
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.DICE_FIRST_PREP_ROLLS));

            prep.CompleteFight(FightOutcome.Win);
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.EXTRA_ROLL_ROLLS_PER_PREP));

            prep.CompleteFight(FightOutcome.Loss);
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(RunRules.EXTRA_ROLL_ROLLS_PER_PREP));

            prep.CompleteLostTry();
            Assert.That(prep.Dice.RollsLeft, Is.EqualTo(0));
        }

        [Test]
        public void FortuneGoldFacesPaySevenAndNineInAPair()
        {
            PrepState lone = PrepWithDice(Face(FaceKind.Gold), ClassFace(0), ClassFace(1));
            Take(lone.Bonuses, BoonKind.Fortune);
            int gold = lone.Gold;
            lone.ClaimFace(0);
            Assert.That(lone.Gold, Is.EqualTo(gold + RunRules.FORTUNE_GOLD_FACE_GOLD));

            PrepState pair = PrepWithDice(Face(FaceKind.Gold), Face(FaceKind.Gold), ClassFace(0));
            Take(pair.Bonuses, BoonKind.Fortune);
            pair.ClaimFace(0);
            Assert.That(pair.Gold, Is.EqualTo(gold + RunRules.FORTUNE_GOLD_FACE_GOLD + RunRules.GOLD_FACE_COMBO_GOLD));
        }

        [Test]
        public void GildedPathGivesTwoGildedFacesOfPickedClassesBeforeTheRunMovesOn()
        {
            RunState run = AtGildedPathPick();
            UnitClass first = run.Prep.Classes[1];
            UnitClass second = run.Prep.Classes[4];
            int saves = 0;
            run.OnSavePoint += () => saves++;

            Assert.That(run.ChooseBoon(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.GildedPathLeft, Is.EqualTo(RunRules.GILDED_PATH_FACES));
            Assert.That(run.MoveTo(run.Choices[0]), Is.EqualTo(RunResult.FacePicksLeft));

            Assert.That(run.PickGildedPathClass(first), Is.EqualTo(RunResult.Ok));
            Assert.That(run.GildedPathLeft, Is.EqualTo(1));
            Assert.That(run.PickGildedPathClass(second), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.SpareFaces, Is.EqualTo(new[] { DieFace.Of(FaceKind.Gilded, first), DieFace.Of(FaceKind.Gilded, second) }));
            Assert.That(run.GildedPathLeft, Is.EqualTo(0));
            Assert.That(saves, Is.EqualTo(3), "the boon and each pick save the run");
            Assert.That(run.PickGildedPathClass(first), Is.EqualTo(RunResult.WrongPhase), "no picks are left");
            Assert.That(run.MoveTo(run.Choices[0]), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void GildedPathTakesOnlyTheRunsClasses()
        {
            RunState run = AtGildedPathPick();
            run.ChooseBoon(0);
            var other = (UnitClass)Enumerable.Range(0, RunRules.CLASS_COUNT).First(i => !run.Prep.Classes.Contains((UnitClass)i));

            Assert.That(run.PickGildedPathClass(other), Is.EqualTo(RunResult.InvalidChoice));
            Assert.That(run.GildedPathLeft, Is.EqualTo(RunRules.GILDED_PATH_FACES));
            Assert.That(run.Prep.Dice.SpareFaces, Is.Empty);
        }

        [Test]
        public void GildedPathGivesBothFacesWhateverTheDiceHold()
        {
            RunState run = AtGildedPathPick();
            KeepClassFaces(run, 0);
            int spares = run.Prep.Dice.SpareFaces.Count;

            run.ChooseBoon(0);

            Assert.That(run.GildedPathLeft, Is.EqualTo(RunRules.GILDED_PATH_FACES), "no Class face on the dice limits it any more");
            Assert.That(run.PickGildedPathClass(run.Prep.Classes[0]), Is.EqualTo(RunResult.Ok));
            Assert.That(run.Prep.Dice.SpareFaces.Count, Is.EqualTo(spares + 1));
        }
    }
}
