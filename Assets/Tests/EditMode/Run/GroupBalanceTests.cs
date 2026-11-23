using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class GroupBalanceTests
    {
        private static readonly UnitCatalog CATALOG = BalanceTestUnits.Catalog();

        private static BalanceFights Fights()
        {
            return new BalanceFights(CATALOG, BalanceTestUnits.Definition, ClassCounters.BuildTable());
        }

        [TestCase(BalanceTier.Early, 40, 70)]
        [TestCase(BalanceTier.Mid, 55, 80)]
        [TestCase(BalanceTier.Late, 65, 90)]
        [TestCase(BalanceTier.Elite, 85, 110)]
        [TestCase(BalanceTier.Boss, 95, 115)]
        public void EachTierHasItsTargetBand(BalanceTier tier, int min, int max)
        {
            BalanceBand band = BalanceTargets.BandOf(tier);

            Assert.That((band.Tier, band.MinPercent, band.MaxPercent), Is.EqualTo((tier, min, max)));
            Assert.That(band.Contains(min) && band.Contains(max), Is.True, "the ends are inside");
            Assert.That(band.Contains(min - 1) || band.Contains(max + 1), Is.False, "just outside is outside");
        }

        [Test]
        public void ANormalGroupTakesItsStagesTierAndEliteAndBossGroupsTheirOwn()
        {
            Assert.That(BalanceTargets.TierOf(BalanceTestUnits.Group("a", GroupKind.Normal, GroupStage.Mid, ("paladin", 1))), Is.EqualTo(BalanceTier.Mid));
            Assert.That(BalanceTargets.TierOf(BalanceTestUnits.Group("b", GroupKind.Elite, GroupStage.Late, ("paladin", 1))), Is.EqualTo(BalanceTier.Elite));
            Assert.That(BalanceTargets.TierOf(BalanceTestUnits.Group("c", GroupKind.Boss, GroupStage.Early, ("paladin", 1))), Is.EqualTo(BalanceTier.Boss));
        }

        [Test]
        public void ABoardThatWinsAMajorityOfTheTrialsBeatsTheEnemyAndStopsEarly()
        {
            BalanceFights fights = Fights();
            TeamSetup weak = fights.EnemyTeam(new[] { new BoardUnit(CATALOG.Find("ranger"), 1) });
            var strong = new[] { new BoardUnit(CATALOG.Find("paladin"), 3), new BoardUnit(CATALOG.Find("wizard"), 3) };
            var feeble = new[] { new BoardUnit(CATALOG.Find("warlock"), 1) };
            TeamSetup tough = fights.EnemyTeam(new[] { new BoardUnit(CATALOG.Find("druid"), 3), new BoardUnit(CATALOG.Find("paladin"), 3) });

            Assert.That(fights.Beats(strong, weak), Is.EqualTo(fights.Fight(strong, weak).IsWon));
            Assert.That(fights.Beats(strong, weak), Is.True);
            Assert.That(fights.Beats(feeble, tough), Is.EqualTo(fights.Fight(feeble, tough).IsWon));
            Assert.That(fights.Beats(feeble, tough), Is.False);
        }

        [Test]
        public void AStrongerGroupNeedsADearerBoardToBeatIt()
        {
            var checker = new GroupBalanceChecker(Fights());
            EnemyGroup weak = BalanceTestUnits.Group("weak", GroupKind.Normal, GroupStage.Early, ("barbarian", 1));
            EnemyGroup strong = BalanceTestUnits.Group("strong", GroupKind.Normal, GroupStage.Early, ("paladin", 2), ("barbarian", 2), ("ranger", 2), ("wizard", 2));

            GroupBalance weakResult = checker.Check(weak);
            GroupBalance strongResult = checker.Check(strong);

            Assert.That(weakResult.IsBeatable, Is.True);
            Assert.That(strongResult.Win == null || strongResult.Win.Gold > weakResult.Win.Gold, Is.True);
        }

        [Test]
        public void AGroupNoReferenceBoardBeatsIsOutsideItsBand()
        {
            var units = new List<(string, int)>();
            for (int i = 0; i < 14; i++)
            {
                units.Add(("paladin", 3));
            }

            GroupBalance result = new GroupBalanceChecker(Fights()).Check(BalanceTestUnits.Group("wall", GroupKind.Boss, GroupStage.Late, units.ToArray()));

            Assert.That(result.IsBeatable, Is.False);
            Assert.That(result.RatioPercent, Is.EqualTo(BalanceRules.NO_WINNING_BOARD_PERCENT));
            Assert.That(result.IsInBand, Is.False);
        }

        [Test]
        public void TheRatioIsTheWinningBoardsGoldOverTheExpectedUnitGoldRounded()
        {
            EnemyGroup group = BalanceTestUnits.Group("g", GroupKind.Normal, GroupStage.Early, ("paladin", 1));
            var win = new ReferenceWin(ReferenceArchetype.All[0], new[] { new BoardUnit(CATALOG.Find("paladin"), 1), new BoardUnit(CATALOG.Find("barbarian"), 2) });

            var result = new GroupBalance(group, 3, 17, 4, win);

            Assert.That(win.Gold, Is.EqualTo(5), "2 gold and 3 gold");
            Assert.That(result.RatioPercent, Is.EqualTo(29), "5 over 17 is 29.4 percent");
            Assert.That(result.IsInBand, Is.False, "below the 40 to 70 band");
            Assert.That(new GroupBalance(group, 3, 10, 4, win).IsInBand, Is.True, "50 percent");
        }

        [Test]
        public void TheReportListsEveryGroupAndIsTheSameEveryTime()
        {
            var groups = new EnemyGroupCatalog(new[]
            {
                BalanceTestUnits.Group("one", GroupKind.Normal, GroupStage.Early, ("barbarian", 1), ("ranger", 1)),
                BalanceTestUnits.Group("two", GroupKind.Elite, GroupStage.Late, ("paladin", 2), ("wizard", 1)),
            });

            string report = BalanceReport.Build(CATALOG, BalanceTestUnits.Definition, groups);

            Assert.That(report, Does.Contain("== Units (1 star) =="));
            Assert.That(report, Does.Contain("== Duels at 1 star").And.Contain("== Duels at 2 star"));
            Assert.That(report, Does.Contain("== Equal gold").And.Contain("== Same-size, same-star teams"));
            Assert.That(report, Does.Contain("== Expected gold by floor").And.Contain("== Enemy groups"));
            Assert.That(report, Does.Contain("one").And.Contain("two"));
            Assert.That(BalanceReport.Build(CATALOG, BalanceTestUnits.Definition, groups), Is.EqualTo(report));
        }
    }
}
