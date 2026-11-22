using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>The merge badge's question: what star level would buying this shop card produce?</summary>
    public class MergePreviewTests
    {
        [Test]
        public void AFreshShopCardMergesWithNothing()
        {
            PrepState prep = NewPrep();

            for (int card = 0; card < RunRules.SHOP_SIZE; card++)
            {
                Assert.That(prep.MergeStarIfBought(card), Is.EqualTo(0));
            }
        }

        [Test]
        public void OneOwnedCopyIsNotEnough()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 1);

            Assert.That(prep.MergeStarIfBought(FindCard(prep, id)), Is.EqualTo(0));
        }

        [Test]
        public void TwoOwnedCopiesMeanTheThirdMergesIntoTwoStars()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);

            Assert.That(prep.MergeStarIfBought(FindCard(prep, id)), Is.EqualTo(2));
        }

        [Test]
        public void OnlyTheCardsOfThatUnitShowTheBadge()
        {
            PrepState prep = NewPrep();
            BuyUnits(prep, UnitId(prep, 0), 2);
            int other = FindCard(prep, UnitId(prep, 1));

            Assert.That(prep.MergeStarIfBought(other), Is.EqualTo(0));
        }

        [Test]
        public void CopiesOnTheBoardCountToo()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);
            MoveOk(prep, Bench(0), Board(3, 1));

            Assert.That(prep.MergeStarIfBought(FindCard(prep, id)), Is.EqualTo(2));
        }

        [Test]
        public void TwoTwoStarCopiesAndTwoOneStarCopiesMeanTheNextBuyCascadesToThreeStars()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 8);

            Assert.That(prep.Roster.Get(Bench(0)).StarLevel, Is.EqualTo(2), "the setup should hold two 2-star copies and two 1-star copies");
            Assert.That(prep.MergeStarIfBought(FindCard(prep, id)), Is.EqualTo(3));
        }

        [Test]
        public void TwoTwoStarCopiesAloneDoNotMakeABadge()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 6);

            Assert.That(prep.MergeStarIfBought(FindCard(prep, id)), Is.EqualTo(0), "a 1-star copy needs two other 1-star copies, whatever 2-star copies there are");
        }

        [Test]
        public void TheBadgeIsGoneOnceTheMergeHasHappened()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 3);

            Assert.That(prep.MergeStarIfBought(FindCard(prep, id)), Is.EqualTo(0));
        }

        [Test]
        public void AFullBenchStillShowsTheBadgeOfACardThatMerges()
        {
            PrepState prep = NewPrep();
            FillBench(prep);
            string id = UnitId(prep, 0);

            Assert.That(prep.MergeStarIfBought(FindCard(prep, id)), Is.EqualTo(2), "two copies of the first class are on the bench, so the third merges without a slot");
        }

        [Test]
        public void AnEmptyOrMissingCardMergesWithNothing()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);
            int card = FindCard(prep, id);
            Assert.That(prep.BuyCard(card), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.MergeStarIfBought(card), Is.EqualTo(0), "the card was bought, so its slot is empty");
            Assert.That(prep.MergeStarIfBought(-1), Is.EqualTo(0));
            Assert.That(prep.MergeStarIfBought(RunRules.SHOP_SIZE), Is.EqualTo(0));
        }

        [Test]
        public void AskingChangesNothing()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 8);
            int card = FindCard(prep, id);
            int version = prep.Version;
            int gold = prep.Gold;
            string shop = ShopText(prep);
            int bench = BenchCount(prep);
            bool changed = false;
            prep.OnChanged += () => changed = true;

            for (int i = 0; i < 3; i++)
            {
                Assert.That(prep.MergeStarIfBought(card), Is.EqualTo(3));
            }

            Assert.That(changed, Is.False);
            Assert.That(prep.Version, Is.EqualTo(version));
            Assert.That(prep.Gold, Is.EqualTo(gold));
            Assert.That(ShopText(prep), Is.EqualTo(shop));
            Assert.That(BenchCount(prep), Is.EqualTo(bench));
        }

        [Test]
        public void TheAnswerMatchesWhatBuyingReallyDoes()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 8);
            int card = FindCard(prep, id);
            int predicted = prep.MergeStarIfBought(card);
            int highestBefore = HighestStarOf(prep);

            Assert.That(prep.BuyCard(card), Is.EqualTo(PrepResult.Ok));

            Assert.That(HighestStarOf(prep), Is.EqualTo(predicted));
            Assert.That(highestBefore, Is.EqualTo(2));
        }

        private static int HighestStarOf(PrepState prep)
        {
            int highest = 0;
            for (int i = 0; i < RunRules.BENCH_SLOTS; i++)
            {
                OwnedUnit unit = prep.Roster.Get(Bench(i));
                if (unit != null && unit.StarLevel > highest)
                {
                    highest = unit.StarLevel;
                }
            }

            return highest;
        }
    }
}
