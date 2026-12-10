using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>Enemy ranks rise within a stage: a unit's rank on a floor is its starting rank plus the rise step for every rise-every floors since the first floor of the stage, at most 27; the group then holds it to the floor's level cap.</summary>
    public class EnemyRankTests
    {
        [TestCase(1, 1, 1, 1, 1, 1)]
        [TestCase(1, 1, 1, 1, 4, 4)]
        [TestCase(1, 1, 2, 1, 4, 7)]
        [TestCase(1, 2, 1, 1, 4, 2)]
        [TestCase(1, 2, 1, 1, 3, 2)]
        [TestCase(1, 2, 2, 1, 4, 3)]
        [TestCase(3, 2, 1, 5, 9, 5)]
        [TestCase(3, 0, 2, 5, 9, 3)]
        [TestCase(8, 1, 1, 10, 13, 11)]
        [TestCase(26, 1, 1, 10, 13, 27)]
        [TestCase(5, 1, 1, 5, 3, 5)]
        public void RankOnAFloorIsTheStartPlusTheStepPerRiseEveryFloorsIntoTheStage(int start, int riseEvery, int riseStep, int firstFloor, int floor, int expected)
        {
            Assert.That(EnemyPlacement.RankOnFloor(start, riseEvery, riseStep, floor, firstFloor), Is.EqualTo(expected));
        }

        [Test]
        public void AGroupUsesTheFirstFloorOfItsStage()
        {
            EnemyGroup mid = BalanceTestUnits.RisingGroup("m", GroupKind.Normal, GroupStage.Mid, 2, 1, ("paladin", 1));
            EnemyPlacement unit = mid.Placements[0];

            Assert.That(mid.FirstFloor, Is.EqualTo(5));
            Assert.That(mid.RankAt(unit, 5), Is.EqualTo(1));
            Assert.That(mid.RankAt(unit, 6), Is.EqualTo(1));
            Assert.That(mid.RankAt(unit, 7), Is.EqualTo(2));
            Assert.That(mid.RankAt(unit, 9), Is.EqualTo(3));
        }

        [Test]
        public void ARiseStepOfTwoGainsTwoRanksAtEachRise()
        {
            EnemyGroup early = BalanceTestUnits.RisingGroup("e", GroupKind.Normal, GroupStage.Early, 1, 2, ("paladin", 1));
            EnemyPlacement unit = early.Placements[0];

            Assert.That(early.RankAt(unit, 1), Is.EqualTo(1));
            Assert.That(early.RankAt(unit, 2), Is.EqualTo(3));
            Assert.That(unit.RankAt(4, early.FirstFloor), Is.EqualTo(7), "as authored");
            Assert.That(early.RankAt(unit, 4), Is.EqualTo(RunRules.EnemyLevelCap(4)), "held to the floor's level cap");
        }

        [TestCase(GroupKind.Normal, GroupStage.Early, 1, 4)]
        [TestCase(GroupKind.Normal, GroupStage.Mid, 5, 9)]
        [TestCase(GroupKind.Normal, GroupStage.Late, 10, 13)]
        [TestCase(GroupKind.Elite, GroupStage.Early, 4, 8)]
        [TestCase(GroupKind.Elite, GroupStage.Late, 9, 12)]
        [TestCase(GroupKind.Boss, GroupStage.Late, 14, 14)]
        public void EveryKindOfGroupHasItsFirstAndLastFloor(GroupKind kind, GroupStage stage, int first, int last)
        {
            Assert.That(RunRules.FirstFloorOfGroup(kind, stage), Is.EqualTo(first));
            Assert.That(RunRules.LastFloorOfGroup(kind, stage), Is.EqualTo(last));
        }
    }
}
