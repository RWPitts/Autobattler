using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>The limits that keep enemies growing at the player's pace: ranks at most the expected rank + 2, and no more units than the Act's board holds (elites and the boss field 1 more).</summary>
    public class EnemyLimitsTests
    {
        private static EnemyPlacement Unit(int rank, int column, int joinOffset = 0, int riseEvery = 0)
        {
            return new EnemyPlacement("paladin", rank, riseEvery, 1, new Cell(column, SimulationRules.ROWS_PER_TEAM), joinOffset);
        }

        [TestCase(1, 3)]
        [TestCase(2, 3)]
        [TestCase(3, 4)]
        [TestCase(4, 4)]
        [TestCase(5, 5)]
        [TestCase(7, 5)]
        [TestCase(8, 6)]
        [TestCase(12, 6)]
        [TestCase(13, 7)]
        [TestCase(14, 7)]
        public void TheMostRankAnEnemyMayHaveIsTheRankOfAUnitFieldedAndWinningSinceFloorOnePlusTwo(int floor, int expected)
        {
            Assert.That(BalanceEconomy.FieldedUnitRankAtFloor(floor) + EnemyLimits.RANK_MARGIN, Is.EqualTo(expected));
            Assert.That(EnemyLimits.MaxRankOnFloor(floor), Is.EqualTo(expected));
        }

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(9)]
        [TestCase(14)]
        public void ANormalGroupMayFieldAsManyUnitsAsTheActsBoardHolds(int floor)
        {
            Assert.That(EnemyLimits.MaxUnitsOnFloor(GroupKind.Normal, floor), Is.EqualTo(3));
            Assert.That(BalanceEconomy.BoardSizeAtFloor(floor), Is.EqualTo(3));
        }

        [TestCase(GroupKind.Elite)]
        [TestCase(GroupKind.Boss)]
        public void ElitesAndTheBossMayFieldOneMore(GroupKind kind)
        {
            for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
            {
                Assert.That(EnemyLimits.MaxUnitsOnFloor(kind, floor), Is.EqualTo(4), "floor " + floor);
            }
        }

        [Test]
        public void AGroupWithinBothLimitsOnEveryFloorHasNoViolations()
        {
            var group = new EnemyGroup("g", GroupKind.Normal, GroupStage.Early, EnemyThreat.Sustains,
                new[] { Unit(2, 0), Unit(2, 1), Unit(2, 2), Unit(3, 3, joinOffset: 1) });

            Assert.That(EnemyLimits.Violations(group), Is.Empty);
        }

        [Test]
        public void AGroupWithMoreUnitsThanTheLimitFieldsOnlyTheLimit()
        {
            var group = new EnemyGroup("g", GroupKind.Normal, GroupStage.Early, EnemyThreat.Sustains,
                new[] { Unit(1, 0), Unit(1, 1), Unit(1, 2), Unit(1, 3) });

            Assert.That(group.PlacementsOn(1).Count, Is.EqualTo(3));
            Assert.That(EnemyLimits.Violations(group), Is.Empty);
        }

        [Test]
        public void AUnitThatRisesPastTheRankLimitOnALaterFloorIsReported()
        {
            var group = new EnemyGroup("g", GroupKind.Normal, GroupStage.Early, EnemyThreat.Sustains,
                new[] { Unit(2, 0, riseEvery: 1), Unit(1, 1) });

            string[] violations = EnemyLimits.Violations(group).ToArray();

            Assert.That(violations, Is.Not.Empty);
            Assert.That(violations[0], Does.Contain("floor 4").And.Contain("rank 5"));
        }
    }
}
