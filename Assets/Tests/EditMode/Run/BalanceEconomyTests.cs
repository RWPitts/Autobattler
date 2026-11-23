using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class BalanceEconomyTests
    {
        [TestCase(1, 10)]
        [TestCase(2, 17)]
        [TestCase(4, 34)]
        [TestCase(14, 164)]
        public void GoldBeforeAFloorIsTheStartPlusTheIncomeOfEveryEarlierWonFight(int floor, int gold)
        {
            Assert.That(BalanceEconomy.GoldBeforeFloor(floor), Is.EqualTo(gold));
        }

        [TestCase(1, 7)]
        [TestCase(2, 11)]
        [TestCase(14, 114)]
        public void SeventyPercentOfThatGoldIsSpentOnUnits(int floor, int unitGold)
        {
            Assert.That(BalanceEconomy.UnitGoldAtFloor(floor), Is.EqualTo(unitGold));
        }

        [TestCase(1, 3)]
        [TestCase(2, 4)]
        [TestCase(4, 4)]
        [TestCase(5, 5)]
        [TestCase(9, 5)]
        [TestCase(10, 6)]
        [TestCase(14, 6)]
        public void TheBoardSizeComesFromTheTwoXpOfEveryEarlierFight(int floor, int boardSize)
        {
            Assert.That(BalanceEconomy.BoardSizeAtFloor(floor), Is.EqualTo(boardSize));
        }

        [TestCase(GroupStage.Early, 1, 4)]
        [TestCase(GroupStage.Mid, 5, 9)]
        [TestCase(GroupStage.Late, 10, 13)]
        public void ANormalGroupIsMeasuredOnTheFirstAndLastFloorOfItsStage(GroupStage stage, int first, int last)
        {
            EnemyGroup group = BalanceTestUnits.Group("g", GroupKind.Normal, stage, ("paladin", 1));

            Assert.That(BalanceEconomy.MeasuredFloorsOf(group), Is.EqualTo(new[] { first, last }));
        }

        [TestCase(GroupStage.Early, 4, 8)]
        [TestCase(GroupStage.Late, 9, 12)]
        public void AnEliteIsMeasuredOnTheFirstAndLastFloorOfItsPool(GroupStage pool, int first, int last)
        {
            EnemyGroup group = BalanceTestUnits.Group("e", GroupKind.Elite, pool, ("paladin", 1));

            Assert.That(BalanceEconomy.MeasuredFloorsOf(group), Is.EqualTo(new[] { first, last }));
        }

        [Test]
        public void TheBossIsMeasuredOnTheBossFloorOnly()
        {
            EnemyGroup boss = BalanceTestUnits.Group("b", GroupKind.Boss, GroupStage.Late, ("paladin", 1));

            Assert.That(BalanceEconomy.MeasuredFloorsOf(boss), Is.EqualTo(new[] { RunRules.BOSS_FLOOR }));
        }

        [TestCase(1, 0, 1)]
        [TestCase(2, 3, 1)]
        [TestCase(3, 6, 2)]
        [TestCase(5, 12, 3)]
        [TestCase(14, 39, 5)]
        public void AUnitFieldedAndWinningSinceFloorOneEarnsThreeXpPerFightAndHasTheRankThatBuys(int floor, int xp, int rank)
        {
            Assert.That(BalanceEconomy.FightXpBeforeFloor(floor), Is.EqualTo(xp));
            Assert.That(BalanceEconomy.FieldedUnitRankAtFloor(floor), Is.EqualTo(rank));
        }

    }
}
