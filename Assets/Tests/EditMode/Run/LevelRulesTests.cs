using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>The level rules that come from the Act: levels 1 to 27, the Act's starting level and XP scale, board size, dice odds, hearts, promotion levels and the expected level per floor.</summary>
    public class LevelRulesTests
    {
        [Test]
        public void LevelsRunFromOneToTwentySevenAndEachAddsTenPercent()
        {
            Assert.That(SimulationRules.MAX_RANK, Is.EqualTo(27));
            Assert.That(SimulationRules.RankMultiplierPermille(1), Is.EqualTo(1000));
            Assert.That(SimulationRules.RankMultiplierPermille(11), Is.EqualTo(2000));
            Assert.That(SimulationRules.RankMultiplierPermille(27), Is.EqualTo(3600));
        }

        [TestCase(1, 1)]
        [TestCase(2, 4)]
        [TestCase(3, 7)]
        [TestCase(5, 13)]
        [TestCase(9, 25)]
        public void TheActsStartingLevelIsAlsoItsXpScale(int act, int level)
        {
            Assert.That(RunRules.ActStartingLevel(act), Is.EqualTo(level));
            Assert.That(RunRules.ActXpScale(act), Is.EqualTo(level));
        }

        [Test]
        public void AnActOutsideTheRunIsRefused()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => RunRules.ActStartingLevel(0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => RunRules.ActStartingLevel(RunRules.ACT_COUNT + 1));
        }

        [TestCase(1, 3)]
        [TestCase(2, 4)]
        [TestCase(3, 4)]
        [TestCase(4, 5)]
        [TestCase(5, 5)]
        [TestCase(6, 6)]
        [TestCase(7, 6)]
        [TestCase(8, 7)]
        [TestCase(9, 7)]
        public void TheBoardSizeComesFromTheAct(int act, int boardSize)
        {
            Assert.That(RunRules.ActBoardSize(act), Is.EqualTo(boardSize));
        }

        [Test]
        public void ThePrepBoardHoldsTheActsSizeAndWiderRanksAddsOne()
        {
            var prep = new PrepState(RunTestSupport.UniformCatalog(), 1);
            Assert.That(prep.BoardSize, Is.EqualTo(RunRules.ActBoardSize(RunRules.CURRENT_ACT)));

            LeaderBoonTestSupport.Take(prep.Bonuses, BoonKind.WiderRanks);

            Assert.That(prep.BoardSize, Is.EqualTo(RunRules.ActBoardSize(RunRules.CURRENT_ACT) + RunRules.WIDER_RANKS_BOARD_BONUS));
        }

        [TestCase(1, 75, 25, 0)]
        [TestCase(2, 55, 35, 10)]
        [TestCase(3, 55, 35, 10)]
        [TestCase(4, 45, 40, 15)]
        [TestCase(5, 45, 40, 15)]
        [TestCase(6, 45, 40, 15)]
        [TestCase(7, 40, 40, 20)]
        [TestCase(8, 40, 40, 20)]
        [TestCase(9, 40, 40, 20)]
        public void TheDiceOddsComeFromTheAct(int act, int odds1, int odds2, int odds3)
        {
            Assert.That(RunRules.DiceOddsPercent(act, 1), Is.EqualTo(odds1));
            Assert.That(RunRules.DiceOddsPercent(act, 2), Is.EqualTo(odds2));
            Assert.That(RunRules.DiceOddsPercent(act, 3), Is.EqualTo(odds3));
            Assert.That(odds1 + odds2 + odds3, Is.EqualTo(RunRules.PERCENT));
        }

        [TestCase(1, 1)]
        [TestCase(9, 1)]
        [TestCase(10, 2)]
        [TestCase(18, 2)]
        [TestCase(19, 3)]
        [TestCase(27, 3)]
        public void AUnitsWorthInHeartsRisesEveryNineLevels(int level, int hearts)
        {
            Assert.That(RunRules.HeartCost(level), Is.EqualTo(hearts));
        }

        [Test]
        public void OldGuardTakesAHeartOffFromLevelTen()
        {
            var bonuses = new RunBonuses();
            LeaderBoonTestSupport.Take(bonuses, BoonKind.OldGuard);

            Assert.That(bonuses.HeartCost(9), Is.EqualTo(1));
            Assert.That(bonuses.HeartCost(10), Is.EqualTo(1));
            Assert.That(bonuses.HeartCost(19), Is.EqualTo(2));
        }

        [Test]
        public void PromotionPicksComeAtFiveFourteenAndTwentyOrTwoLevelsEarlyWithTheDrillmaster()
        {
            var bonuses = new RunBonuses();
            Assert.That(bonuses.PickLevel(PromotionPick.Branch), Is.EqualTo(5));
            Assert.That(bonuses.PickLevel(PromotionPick.Upgrade), Is.EqualTo(14));
            Assert.That(bonuses.PickLevel(PromotionPick.Capstone), Is.EqualTo(20));

            bonuses.SetLeader(LeaderKind.Drillmaster);

            Assert.That(bonuses.PickLevel(PromotionPick.Branch), Is.EqualTo(3));
            Assert.That(bonuses.PickLevel(PromotionPick.Upgrade), Is.EqualTo(12));
            Assert.That(bonuses.PickLevel(PromotionPick.Capstone), Is.EqualTo(18));
        }

        [TestCase(1, 1, 1)]
        [TestCase(1, 7, 1)]
        [TestCase(1, 8, 2)]
        [TestCase(1, 14, 3)]
        [TestCase(5, 1, 13)]
        [TestCase(5, 14, 15)]
        [TestCase(9, 14, 27)]
        public void TheExpectedLevelRisesEvenlyFromTheStartingLevelToThreeTimesTheActAtTheBoss(int act, int floor, int level)
        {
            Assert.That(RunRules.ExpectedLevelAtFloor(act, floor), Is.EqualTo(level));
        }

        [Test]
        public void EnemiesFightAtMostTwoLevelsAboveTheExpectedLevel()
        {
            Assert.That(RunRules.EnemyLevelCap(1), Is.EqualTo(3));
            Assert.That(RunRules.EnemyLevelCap(RunRules.BOSS_FLOOR), Is.EqualTo(5));
        }

        [TestCase(1, 3, 3)]
        [TestCase(2, 3, 4)]
        [TestCase(2, 6, 6)]
        [TestCase(9, 1, 25)]
        public void RewardRecruitsKeepTheirAuthoredLevelOrJoinAtTheActsStartingLevel(int act, int authoredRank, int expectedRank)
        {
            Assert.That(RunRules.RewardRecruitRank(authoredRank, act), Is.EqualTo(expectedRank));
        }
    }
}
