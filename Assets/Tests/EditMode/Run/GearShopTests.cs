using Autobattler.Simulation;
using NUnit.Framework;
using UnityEngine;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>The prep's gear shop: 4 normal pieces, buying, the reroll, the freeze, the free refresh after a win, and the save.</summary>
    public class GearShopTests
    {
        private static PrepState NewShopPrep(int gold = 100, int seed = 1)
        {
            return new PrepState(RunTestSupport.UniformCatalog(), seed, gold, RunTestContent.Gear());
        }

        private static string CardsText(GearShop shop)
        {
            var cards = new string[shop.Size];
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = shop.CardAt(i)?.ToString() ?? "-";
            }

            return string.Join("/", cards);
        }

        private static int PriceOf(PrepState prep, int card)
        {
            return prep.Gear.Find(prep.GearShop.CardAt(card).Value).Price;
        }

        [Test]
        public void ANewPrepShopShowsFourNormalPieces()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                PrepState prep = NewShopPrep(seed: seed);

                Assert.That(prep.GearShop.Size, Is.EqualTo(RunRules.GEAR_SHOP_SIZE));
                Assert.That(prep.GearShop.IsFrozen, Is.False);
                for (int i = 0; i < prep.GearShop.Size; i++)
                {
                    OwnedGear? card = prep.GearShop.CardAt(i);
                    Assert.That(card.HasValue, "seed " + seed + " card " + i);
                    Assert.That(prep.Gear.Find(card.Value).Kind, Is.EqualTo(GearKind.Normal), "seed " + seed + " card " + i);
                }
            }
        }

        [Test]
        public void WithoutGearTheShopHasNoCards()
        {
            PrepState prep = RunTestSupport.NewPrep();

            for (int i = 0; i < prep.GearShop.Size; i++)
            {
                Assert.That(prep.GearShop.CardAt(i), Is.Null);
            }

            Assert.That(prep.BuyGear(0), Is.EqualTo(PrepResult.EmptyCard));
        }

        [Test]
        public void BuyingACardPaysItsPricePutsThePieceInTheArmoryAndEmptiesTheCard()
        {
            PrepState prep = NewShopPrep(gold: 10);
            OwnedGear piece = prep.GearShop.CardAt(2).Value;
            int changes = 0;
            prep.OnChanged += () => changes++;

            Assert.That(prep.CheckBuyGear(2), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.BuyGear(2), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(10 - RunRules.NORMAL_GEAR_PRICE));
            Assert.That(prep.Armory.Pieces, Is.EqualTo(new[] { piece }));
            Assert.That(prep.GearShop.CardAt(2), Is.Null);
            Assert.That(prep.GearShop.CardAt(0), Is.Not.Null);
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void ABoughtCardOrAMissingCardCannotBeBought()
        {
            PrepState prep = NewShopPrep();
            prep.BuyGear(0);
            int gold = prep.Gold;

            Assert.That(prep.BuyGear(0), Is.EqualTo(PrepResult.EmptyCard));
            Assert.That(prep.BuyGear(-1), Is.EqualTo(PrepResult.InvalidCard));
            Assert.That(prep.BuyGear(RunRules.GEAR_SHOP_SIZE), Is.EqualTo(PrepResult.InvalidCard));
            Assert.That(prep.Gold, Is.EqualTo(gold));
            Assert.That(prep.Armory.Pieces.Count, Is.EqualTo(1));
        }

        [Test]
        public void WithoutEnoughGoldABuyIsRefusedAndNothingChanges()
        {
            PrepState prep = NewShopPrep(gold: 0);
            prep.AddGold(PriceOf(prep, 0) - 1);
            string cards = CardsText(prep.GearShop);

            Assert.That(prep.CheckBuyGear(0), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.BuyGear(0), Is.EqualTo(PrepResult.NotEnoughGold));

            Assert.That(prep.Gold, Is.EqualTo(PriceOf(prep, 0) - 1));
            Assert.That(CardsText(prep.GearShop), Is.EqualTo(cards));
            Assert.That(prep.Armory.Pieces, Is.Empty);
        }

        [Test]
        public void ARerollCostsTwoGoldAndFillsEveryCard()
        {
            PrepState prep = NewShopPrep(gold: 10);
            prep.BuyGear(1);
            int gold = prep.Gold;

            Assert.That(prep.CheckRerollGearShop(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.RerollGearShop(), Is.EqualTo(PrepResult.Ok));

            Assert.That(RunRules.GEAR_REROLL_COST, Is.EqualTo(2));
            Assert.That(prep.Gold, Is.EqualTo(gold - RunRules.GEAR_REROLL_COST));
            for (int i = 0; i < prep.GearShop.Size; i++)
            {
                Assert.That(prep.GearShop.CardAt(i), Is.Not.Null);
            }
        }

        [Test]
        public void ARerollWithoutEnoughGoldIsRefused()
        {
            PrepState prep = NewShopPrep(gold: RunRules.GEAR_REROLL_COST - 1);
            string cards = CardsText(prep.GearShop);

            Assert.That(prep.CheckRerollGearShop(), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.RerollGearShop(), Is.EqualTo(PrepResult.NotEnoughGold));

            Assert.That(prep.Gold, Is.EqualTo(RunRules.GEAR_REROLL_COST - 1));
            Assert.That(CardsText(prep.GearShop), Is.EqualTo(cards));
        }

        [Test]
        public void ARerollClearsTheFreeze()
        {
            PrepState prep = NewShopPrep();
            prep.ToggleGearShopFreeze();

            prep.RerollGearShop();

            Assert.That(prep.GearShop.IsFrozen, Is.False);
        }

        [Test]
        public void TheFreezeTogglesAndIsAlwaysAllowed()
        {
            PrepState prep = NewShopPrep(gold: 0);
            int changes = 0;
            prep.OnChanged += () => changes++;

            Assert.That(prep.CheckToggleGearShopFreeze(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.ToggleGearShopFreeze(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.GearShop.IsFrozen, Is.True);
            Assert.That(prep.ToggleGearShopFreeze(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.GearShop.IsFrozen, Is.False);
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void AWonFightRefreshesTheShopForFree()
        {
            PrepState prep = NewShopPrep();
            prep.BuyGear(0);
            int gold = prep.Gold;

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.GearShop.CardAt(0), Is.Not.Null);
            Assert.That(prep.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void AFrozenShopKeepsItsCardsThroughOneWinThenRefreshes()
        {
            PrepState prep = NewShopPrep();
            prep.BuyGear(0);
            prep.ToggleGearShopFreeze();
            string cards = CardsText(prep.GearShop);

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(CardsText(prep.GearShop), Is.EqualTo(cards));
            Assert.That(prep.GearShop.IsFrozen, Is.False);

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.GearShop.CardAt(0), Is.Not.Null);
        }

        [Test]
        public void ARunsLostTryDoesNotRefreshTheShopButAWinDoes()
        {
            RunState run = RunTestPlay.StartWithoutLeader(RunTestContent.Create(QuietEvent()), 1);
            run.MoveTo(run.Choices[0]);
            run.Prep.AddGold(100);
            PlaceUnit(run, BoardSlot(0));
            run.Prep.BuyGear(0);
            string cards = CardsText(run.Prep.GearShop);

            run.ResolveFight(FightOutcome.Loss);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Prep));
            Assert.That(CardsText(run.Prep.GearShop), Is.EqualTo(cards));

            run.ResolveFight(FightOutcome.Win);

            Assert.That(run.Prep.GearShop.CardAt(0), Is.Not.Null);
        }

        [Test]
        public void TheShopAndItsFreezeSurviveTheSave()
        {
            PrepState prep = NewShopPrep();
            prep.BuyGear(1);
            prep.ToggleGearShopFreeze();
            string json = JsonUtility.ToJson(prep.Save());

            PrepState loaded = PrepState.Restore(RunTestSupport.UniformCatalog(), JsonUtility.FromJson<PrepSaveData>(json), RunTestContent.Gear());

            Assert.That(CardsText(loaded.GearShop), Is.EqualTo(CardsText(prep.GearShop)));
            Assert.That(loaded.GearShop.IsFrozen, Is.True);
            loaded.CompleteFight(FightOutcome.Win);
            prep.CompleteFight(FightOutcome.Win);
            loaded.RerollGearShop();
            prep.RerollGearShop();
            Assert.That(CardsText(loaded.GearShop), Is.EqualTo(CardsText(prep.GearShop)), "the same random numbers follow");
        }

        [Test]
        public void ASavedShopThatDoesNotFitIsRefused()
        {
            PrepSaveData shortShop = NewShopPrep().Save();
            shortShop.shopIds = new[] { RunTestContent.BLADE };
            PrepSaveData noShop = NewShopPrep().Save();
            noShop.shopIds = null;
            PrepSaveData abilityPiece = NewShopPrep().Save();
            abilityPiece.shopIds[0] = RunTestContent.CHARM;
            PrepSaveData unknownPiece = NewShopPrep().Save();
            unknownPiece.shopIds[0] = "gear.test.none";

            foreach (PrepSaveData data in new[] { shortShop, noShop, abilityPiece, unknownPiece })
            {
                Assert.Throws<RunSaveException>(() => PrepState.Restore(RunTestSupport.UniformCatalog(), data, RunTestContent.Gear()));
            }
        }
    }
}
