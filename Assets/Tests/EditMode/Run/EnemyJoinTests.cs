using System;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>Enemy units can join on a later floor of their stage: the team of a floor holds only the units that have joined by then, and a unit's rank counts from the floor it joins.</summary>
    public class EnemyJoinTests
    {
        private static EnemyPlacement Unit(string id, int rank, int column, int joinOffset = 0, int riseEvery = 0, int riseStep = 1)
        {
            return new EnemyPlacement(id, rank, riseEvery, riseStep, new Cell(column, SimulationRules.ROWS_PER_TEAM), joinOffset);
        }

        private static EnemyGroup EarlyGroup(params EnemyPlacement[] placements)
        {
            return new EnemyGroup("g", GroupKind.Normal, GroupStage.Early, EnemyThreat.DivesBackLine, placements);
        }

        [TestCase(0, 1, 1, true)]
        [TestCase(0, 3, 1, true)]
        [TestCase(2, 1, 1, false)]
        [TestCase(2, 2, 1, false)]
        [TestCase(2, 3, 1, true)]
        [TestCase(2, 4, 1, true)]
        [TestCase(1, 5, 5, false)]
        [TestCase(1, 6, 5, true)]
        public void AUnitIsThereFromTheFloorItsOffsetPutsAfterTheFirstFloorOfTheStage(int joinOffset, int floor, int firstFloor, bool expected)
        {
            Assert.That(EnemyPlacement.IsPresentOn(joinOffset, floor, firstFloor), Is.EqualTo(expected));
            Assert.That(Unit("u", 1, 0, joinOffset).IsPresentOn(floor, firstFloor), Is.EqualTo(expected));
        }

        [Test]
        public void TheTeamOfAFloorHoldsOnlyTheUnitsThatHaveJoined()
        {
            EnemyGroup group = EarlyGroup(Unit("paladin", 2, 0), Unit("wizard", 3, 2, joinOffset: 1), Unit("cleric", 3, 3, joinOffset: 3));

            Assert.That(group.PlacementsOn(1).Count, Is.EqualTo(1));
            Assert.That(group.PlacementsOn(2).Count, Is.EqualTo(2));
            Assert.That(group.PlacementsOn(3).Count, Is.EqualTo(2));
            Assert.That(group.PlacementsOn(4).Count, Is.EqualTo(3));
            Assert.That(group.PlacementsOn(2)[1].UnitId, Is.EqualTo("wizard"));
        }

        [Test]
        public void TheFightTeamKeepsTheGroupsOrderAndLeavesOutTheUnitsThatHaveNotJoined()
        {
            EnemyGroup group = EarlyGroup(Unit("paladin", 2, 0), Unit("wizard", 3, 2, joinOffset: 2), Unit("rogue", 2, 1));

            TeamSetup floorOne = group.BuildTeam(BalanceTestUnits.Definition, 1);
            TeamSetup floorThree = group.BuildTeam(BalanceTestUnits.Definition, 3);

            Assert.That(floorOne.Placements.Count, Is.EqualTo(2));
            Assert.That(floorOne.Placements[1].Definition.Name, Is.EqualTo("rogue"));
            Assert.That(floorThree.Placements.Count, Is.EqualTo(3));
            Assert.That(floorThree.Placements[1].Definition.Name, Is.EqualTo("wizard"));
            Assert.That(floorThree.Placements[1].Rank, Is.EqualTo(3));
        }

        [Test]
        public void ANormalGroupFieldsAtMostTheActsBoardSizeInTheGroupsOrder()
        {
            EnemyGroup group = EarlyGroup(Unit("paladin", 1, 0), Unit("rogue", 1, 1), Unit("wizard", 1, 2, joinOffset: 1), Unit("cleric", 1, 3), Unit("ranger", 1, 4));

            Assert.That(group.PlacementsOn(1).Select(p => p.UnitId), Is.EqualTo(new[] { "paladin", "rogue", "cleric" }));
            Assert.That(group.PlacementsOn(2).Select(p => p.UnitId), Is.EqualTo(new[] { "paladin", "rogue", "wizard" }));
            Assert.That(group.BuildTeam(BalanceTestUnits.Definition, 2).Placements.Count, Is.EqualTo(3));
        }

        [TestCase(GroupKind.Elite, GroupStage.Early)]
        [TestCase(GroupKind.Boss, GroupStage.Late)]
        public void AnEliteAndTheBossFieldOneMoreInTheGroupsOrder(GroupKind kind, GroupStage stage)
        {
            var group = new EnemyGroup("e", kind, stage, EnemyThreat.Armored,
                new[] { Unit("paladin", 1, 0), Unit("rogue", 1, 1), Unit("wizard", 1, 2), Unit("cleric", 1, 3), Unit("ranger", 1, 4), Unit("druid", 1, 5) });

            Assert.That(group.PlacementsOn(group.FirstFloor).Select(p => p.UnitId), Is.EqualTo(new[] { "paladin", "rogue", "wizard", "cleric" }));
            Assert.That(group.PlacementsOn(group.LastFloor).Count, Is.EqualTo(RunRules.ActBoardSize(RunRules.CURRENT_ACT) + RunRules.ELITE_BOSS_EXTRA_UNITS));
        }

        [Test]
        public void ATutorialGroupHasThePlainBoardSize()
        {
            Assert.That(RunRules.EnemyUnitLimit(GroupKind.Tutorial, RunRules.CURRENT_ACT), Is.EqualTo(RunRules.EnemyUnitLimit(GroupKind.Normal, RunRules.CURRENT_ACT)));
        }

        [Test]
        public void AJoinersRankCountsFromTheFloorItJoinsOn()
        {
            EnemyGroup group = EarlyGroup(Unit("paladin", 1, 0), Unit("wizard", 1, 1, joinOffset: 1, riseEvery: 1, riseStep: 1));
            EnemyPlacement joiner = group.Placements[1];

            Assert.That(group.RankAt(joiner, 2), Is.EqualTo(1), "the rank it joins with");
            Assert.That(group.RankAt(joiner, 3), Is.EqualTo(2));
            Assert.That(group.RankAt(joiner, 4), Is.EqualTo(3));
        }

        [Test]
        public void AGroupNeedsAUnitThatIsThereFromTheStartAndNoJoinerAfterTheLastFloor()
        {
            Assert.Throws<ArgumentException>(() => EarlyGroup(Unit("paladin", 1, 0, joinOffset: 1)));
            Assert.Throws<ArgumentException>(() => EarlyGroup(Unit("paladin", 1, 0), Unit("rogue", 1, 1, joinOffset: 4)));
            Assert.DoesNotThrow(() => EarlyGroup(Unit("paladin", 1, 0), Unit("rogue", 1, 1, joinOffset: 3)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Unit("paladin", 1, 0, joinOffset: -1));
        }

        [Test]
        public void TheBossHasNoRoomToJoinLate()
        {
            Assert.Throws<ArgumentException>(() => new EnemyGroup("b", GroupKind.Boss, GroupStage.Late, EnemyThreat.Sustains, new[] { Unit("paladin", 1, 0), Unit("rogue", 1, 1, joinOffset: 1) }));
        }
    }
}
