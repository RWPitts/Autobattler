using System.Collections.Generic;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>The events a screen listens to for what a prep action did (a landing, a training, a rank-up, a level-up, a new shop), and the no-change move check.</summary>
    public class PrepEventTests
    {
        private readonly List<Slot> bought = new List<Slot>();
        private readonly List<TrainInfo> trained = new List<TrainInfo>();
        private readonly List<int> levelUps = new List<int>();
        private int shopRefreshes;

        [SetUp]
        public void ClearLogs()
        {
            bought.Clear();
            trained.Clear();
            levelUps.Clear();
            shopRefreshes = 0;
        }

        [Test]
        public void ABuyIntoAFreeSlotReportsThatSlotAndNoTraining()
        {
            PrepState prep = Listen(NewPrep());

            BuyUnits(prep, UnitId(prep, 0), 2);

            Assert.That(bought, Is.EqualTo(new[] { Bench(0), Bench(1) }));
            Assert.That(trained, Is.Empty);
        }

        [Test]
        public void EveryCopyOfAnOwnedUnitLandsOnItsOwnSlot()
        {
            PrepState prep = Listen(NewPrep());

            BuyUnits(prep, UnitId(prep, 0), 3);

            Assert.That(bought, Is.EqualTo(new[] { Bench(0), Bench(1), Bench(2) }));
            Assert.That(trained, Is.Empty, "copies wait on the bench until the player trains with them");
        }

        [Test]
        public void TrainingReportsTheCopyTheTargetAndTheXpWithoutALanding()
        {
            PrepState prep = NewPrep();
            string id = UnitId(prep, 0);
            BuyUnits(prep, id, 2);
            MoveOk(prep, Bench(0), Board(2, 1));
            Listen(prep);

            prep.TrainUnit(Bench(1), Board(2, 1));

            Assert.That(trained.Count, Is.EqualTo(1));
            Assert.That(trained[0].Entry.Id, Is.EqualTo(id));
            Assert.That(trained[0].Copy, Is.EqualTo(Bench(1)));
            Assert.That(trained[0].Target, Is.EqualTo(Board(2, 1)));
            Assert.That(trained[0].XpGained, Is.EqualTo(RunRules.TRAIN_XP + UnitXp.Total(RunRules.RECRUIT_RANK, 0)));
            Assert.That(trained[0].RankedUp, Is.True);
            Assert.That(bought, Is.Empty);
        }


        [Test]
        public void RefusedActionsRaiseNothing()
        {
            PrepState prep = Listen(NewPrep(gold: 0));

            prep.BuyCard(0);
            prep.Reroll();
            prep.BuyXp();

            Assert.That(bought, Is.Empty);
            Assert.That(trained, Is.Empty);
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

            Assert.That(levelUps, Is.EqualTo(new[] { 2, 3, 4 }));
        }

        [Test]
        public void CompletingAFightReportsALevelUpAndAFreshShop()
        {
            PrepState prep = Listen(NewPrep());

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(levelUps, Is.EqualTo(new[] { 2 }));
            Assert.That(shopRefreshes, Is.EqualTo(1));
        }

        [Test]
        public void CompletingAFightWithAFrozenShopReportsNoFreshShop()
        {
            PrepState prep = Listen(NewPrep());
            prep.ToggleFreeze();

            prep.CompleteFight(FightOutcome.Win);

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
            prep.OnTrained += info => trained.Add(info);
            prep.OnLeveledUp += level => levelUps.Add(level);
            prep.OnShopRefreshed += () => shopRefreshes++;
            return prep;
        }
    }
}
