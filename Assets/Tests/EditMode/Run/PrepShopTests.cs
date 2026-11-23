using System.Collections.Generic;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class PrepShopTests
    {
        [Test]
        public void ANewRunStartsWithThreeCards()
        {
            PrepState prep = NewPrep();

            for (int card = 0; card < RunRules.SHOP_SIZE; card++)
            {
                Assert.That(prep.Shop.CardAt(card), Is.Not.Null);
            }

            Assert.That(prep.Shop.IsFrozen, Is.False);
        }

        [Test]
        public void ShopPricesFollowThePartyLevel()
        {
            var prep = new PrepState(TieredCatalog(), 3, RICH);
            var pricesAtLevelOne = new HashSet<int>();
            for (int i = 0; i < 100; i++)
            {
                prep.Reroll();
                for (int card = 0; card < RunRules.SHOP_SIZE; card++)
                {
                    pricesAtLevelOne.Add(prep.Shop.CardAt(card).Price);
                }
            }

            for (int fight = 0; fight < 35; fight++)
            {
                prep.CompleteFight(FightOutcome.Win);
            }

            var pricesAtLevelSix = new HashSet<int>();
            for (int i = 0; i < 100; i++)
            {
                prep.Reroll();
                for (int card = 0; card < RunRules.SHOP_SIZE; card++)
                {
                    pricesAtLevelSix.Add(prep.Shop.CardAt(card).Price);
                }
            }

            Assert.That(prep.Party.Level, Is.EqualTo(RunRules.MAX_PARTY_LEVEL));
            Assert.That(pricesAtLevelOne, Is.EquivalentTo(new[] { 1 }));
            Assert.That(pricesAtLevelSix, Is.EquivalentTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void ABoughtCardLeavesItsSlotEmptyUntilTheNextRefresh()
        {
            PrepState prep = NewPrep();

            Assert.That(prep.BuyCard(1), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Shop.CardAt(1), Is.Null);
            Assert.That(prep.Shop.CardAt(0), Is.Not.Null);
            Assert.That(prep.BuyCard(1), Is.EqualTo(PrepResult.EmptyCard));

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Shop.CardAt(1), Is.Not.Null);
        }

        [Test]
        public void RerollCostsTwoGoldAndRollsThreeNewCards()
        {
            PrepState prep = NewPrep(gold: 10);
            prep.BuyCard(0);
            prep.BuyCard(2);
            int goldBefore = prep.Gold;

            Assert.That(prep.Reroll(), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(goldBefore - RunRules.REROLL_COST));
            for (int card = 0; card < RunRules.SHOP_SIZE; card++)
            {
                Assert.That(prep.Shop.CardAt(card), Is.Not.Null);
            }
        }

        [Test]
        public void RerollIsRefusedWhenGoldIsShort()
        {
            PrepState prep = NewPrep(gold: 1);
            string shopBefore = ShopText(prep);
            int version = prep.Version;

            Assert.That(prep.Reroll(), Is.EqualTo(PrepResult.NotEnoughGold));

            Assert.That(prep.Gold, Is.EqualTo(1));
            Assert.That(ShopText(prep), Is.EqualTo(shopBefore));
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [Test]
        public void RerollWithExactlyTwoGoldWorks()
        {
            PrepState prep = NewPrep(gold: 2);

            Assert.That(prep.Reroll(), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.Gold, Is.EqualTo(0));
        }

        [Test]
        public void RerollClearsTheFreeze()
        {
            PrepState prep = NewPrep();
            prep.ToggleFreeze();
            Assert.That(prep.Shop.IsFrozen, Is.True);

            prep.Reroll();

            Assert.That(prep.Shop.IsFrozen, Is.False);
        }

        [Test]
        public void FreezeIsAToggle()
        {
            PrepState prep = NewPrep();

            prep.ToggleFreeze();
            Assert.That(prep.Shop.IsFrozen, Is.True);

            prep.ToggleFreeze();
            Assert.That(prep.Shop.IsFrozen, Is.False);
        }

        [Test]
        public void AFrozenShopKeepsItsCardsEmptySlotsIncludedThroughTheNextRefreshThenUnfreezes()
        {
            PrepState prep = NewPrep();
            prep.BuyCard(1);
            prep.ToggleFreeze();
            string frozenCards = ShopText(prep).Replace(" frozen", "");
            Assert.That(frozenCards, Does.Contain("-"));

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(ShopText(prep), Is.EqualTo(frozenCards));
            Assert.That(prep.Shop.IsFrozen, Is.False);

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Shop.CardAt(1), Is.Not.Null);
        }

        [Test]
        public void AFreezeStillHoldsWhenTheFightRaisesThePartyLevel()
        {
            PrepState prep = NewPrep();
            prep.ToggleFreeze();
            string frozenCards = ShopText(prep).Replace(" frozen", "");

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Party.Level, Is.EqualTo(2));
            Assert.That(ShopText(prep), Is.EqualTo(frozenCards));
        }

        [Test]
        public void CompleteFightRefreshesTheShopForFree()
        {
            PrepState prep = NewPrep(gold: 10);
            prep.BuyCard(0);
            prep.BuyCard(1);
            prep.BuyCard(2);
            int goldBefore = prep.Gold;

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(prep.Gold, Is.EqualTo(goldBefore));
            for (int card = 0; card < RunRules.SHOP_SIZE; card++)
            {
                Assert.That(prep.Shop.CardAt(card), Is.Not.Null);
            }
        }
    }
}
