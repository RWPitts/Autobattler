using System.Collections.Generic;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>The events a screen listens to for what a prep action did (a landing, a merge, a level-up, a new shop), and the no-change move check.</summary>
    public class PrepEventTests
    {
        private readonly List<Slot> bought = new List<Slot>();
        private readonly List<MergeInfo> merges = new List<MergeInfo>();
        private readonly List<int> levelUps = new List<int>();
        private int shopRefreshes;

        [SetUp]
        public void ClearLogs()
        {
            bought.Clear();
            merges.Clear();
            levelUps.Clear();
            shopRefreshes = 0;
        }

        [Test]
        public void ABuyIntoAFreeSlotReportsThatSlotAndNoMerge()
        {
            PrepState prep = Listen(NewPrep());

            BuyUnits(prep, UnitId(prep, 0), 2);

            Assert.That(bought, Is.EqualTo(new[] { Bench(0), Bench(1) }));
            Assert.That(merges, Is.Empty);
        }

        [Test]
        public void TheThirdCopyReportsAMergeAndNoLanding()
        {
            PrepState prep = Listen(NewPrep());
            string id = UnitId(prep, 0);

            BuyUnits(prep, id, 3);

            Assert.That(bought.Count, Is.EqualTo(2));
            Assert.That(merges.Count, Is.EqualTo(1));
            MergeInfo merge = merges[0];
            Assert.That(merge.Entry.Id, Is.EqualTo(id));
            Assert.That(merge.StarLevel, Is.EqualTo(2));
            Assert.That(merge.Target, Is.EqualTo(Bench(0)));
            Assert.That(merge.Sources, Is.EqualTo(new[] { Bench(0), Bench(1) }));
            Assert.That(merge.IncludesBoughtCard, Is.True);
        }

        [Test]
        public void AMergeTakesTheBoardCellOfACopyThatStandsOnTheBoard()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);
            MoveOk(prep, Bench(1), Board(2, 1));
            Listen(prep);

            BuyUnits(prep, id, 1);

            Assert.That(merges.Count, Is.EqualTo(1));
            Assert.That(merges[0].Target, Is.EqualTo(Board(2, 1)));
            Assert.That(merges[0].Sources, Is.EquivalentTo(new[] { Bench(0), Board(2, 1) }));
        }

        [Test]
        public void NineCopiesReportThreeTwoStarMergesThenAThreeStarFromThreeSlots()
        {
            PrepState prep = Listen(NewPrep());

            BuyUnits(prep, UnitId(prep, 0), 9);

            var stars = new List<int>();
            foreach (MergeInfo merge in merges)
            {
                stars.Add(merge.StarLevel);
            }

            Assert.That(stars, Is.EqualTo(new[] { 2, 2, 2, 3 }));
            MergeInfo last = merges[3];
            Assert.That(last.Sources.Count, Is.EqualTo(3));
            Assert.That(last.IncludesBoughtCard, Is.False);
            Assert.That(last.Target, Is.EqualTo(Bench(0)));
        }

        [Test]
        public void RefusedActionsRaiseNothing()
        {
            PrepState prep = Listen(NewPrep(gold: 0));

            prep.BuyCard(0);
            prep.Reroll();
            prep.BuyXp();

            Assert.That(bought, Is.Empty);
            Assert.That(merges, Is.Empty);
            Assert.That(levelUps, Is.Empty);
            Assert.That(shopRefreshes, Is.EqualTo(0));
        }

        [Test]
        public void BuyingXpReportsEachNewLevelAndOnlyThose()
        {
            PrepState prep = Listen(NewPrep());

            prep.BuyXp();
            prep.BuyXp();
            prep.BuyXp();

            Assert.That(levelUps, Is.EqualTo(new[] { 2, 3 }));
        }

        [Test]
        public void CompletingAFightReportsALevelUpAndAFreshShop()
        {
            PrepState prep = Listen(NewPrep());

            prep.CompleteFight();

            Assert.That(levelUps, Is.EqualTo(new[] { 2 }));
            Assert.That(shopRefreshes, Is.EqualTo(1));
        }

        [Test]
        public void CompletingAFightWithAFrozenShopReportsNoFreshShop()
        {
            PrepState prep = Listen(NewPrep());
            prep.ToggleFreeze();

            prep.CompleteFight();

            Assert.That(shopRefreshes, Is.EqualTo(0));
        }

        [Test]
        public void ARerollReportsAFreshShop()
        {
            PrepState prep = Listen(NewPrep());

            prep.Reroll();
            prep.Reroll();

            Assert.That(shopRefreshes, Is.EqualTo(2));
        }

        [Test]
        public void CheckMoveGivesTheVerdictOfMoveUnitAndChangesNothing()
        {
            PrepState prep = NewPrep();
            for (int i = 0; i < 4; i++)
            {
                Assert.That(BuyUnit(prep, UnitId(prep, i)), Is.EqualTo(PrepResult.Ok));
            }

            MoveOk(prep, Bench(0), Board(0, 0));
            MoveOk(prep, Bench(1), Board(1, 0));
            MoveOk(prep, Bench(2), Board(2, 0));
            int version = prep.Version;

            Assert.That(prep.CheckMove(Bench(3), Board(3, 0)), Is.EqualTo(PrepResult.BoardFull));
            Assert.That(prep.CheckMove(Bench(3), Board(0, 0)), Is.EqualTo(PrepResult.Ok), "A swap with a placed unit is allowed.");
            Assert.That(prep.CheckMove(Bench(3), Bench(5)), Is.EqualTo(PrepResult.Ok));
            Assert.That(prep.CheckMove(Bench(6), Board(3, 0)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.Version, Is.EqualTo(version), "Checking is not an action.");
            Assert.That(prep.MoveUnit(Bench(3), Board(3, 0)), Is.EqualTo(PrepResult.BoardFull));
        }

        private PrepState Listen(PrepState prep)
        {
            prep.OnUnitBought += slot => bought.Add(slot);
            prep.OnMerged += merge => merges.Add(merge);
            prep.OnLeveledUp += level => levelUps.Add(level);
            prep.OnShopRefreshed += () => shopRefreshes++;
            return prep;
        }
    }
}
