using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>The plain-data definitions the game layer fills from assets (enemy groups, events, RunTestContent.Gear()), the content a run needs, and how a fight's result becomes the run's outcome.</summary>
    public class RunContentTests
    {
        private static EnemyPlacement Placement(string id = "Paladin1", int rank = 1, int column = 3, int row = 4, int riseEvery = 0, int riseStep = 1)
        {
            return new EnemyPlacement(id, rank, riseEvery, riseStep, new Cell(column, row));
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void EnemiesStandInRowsThreeToFive(int row)
        {
            Assert.DoesNotThrow(() => Placement(row: row));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(6)]
        public void AnEnemyOutsideTheEnemyHalfIsRefused(int row)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Placement(row: row));
        }

        [Test]
        public void AnEnemyNeedsAUnitAValidRankAndAColumnOnTheBoard()
        {
            Assert.Throws<ArgumentException>(() => Placement(id: ""));
            Assert.Throws<ArgumentOutOfRangeException>(() => Placement(rank: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Placement(rank: SimulationRules.MAX_RANK + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Placement(riseEvery: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Placement(riseStep: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Placement(column: 7));
            Assert.Throws<ArgumentOutOfRangeException>(() => Placement(column: -1));
        }

        [Test]
        public void AGroupNeedsAnIdAtLeastOneEnemyAndSeparateCells()
        {
            Assert.Throws<ArgumentException>(() => new EnemyGroup("", GroupKind.Normal, GroupStage.Early, EnemyThreat.DivesBackLine, new[] { Placement() }));
            Assert.Throws<ArgumentException>(() => new EnemyGroup("g", GroupKind.Normal, GroupStage.Early, EnemyThreat.DivesBackLine, new EnemyPlacement[0]));
            Assert.Throws<ArgumentException>(() => new EnemyGroup("g", GroupKind.Normal, GroupStage.Early, EnemyThreat.DivesBackLine, new[] { Placement(), Placement("Rogue1") }));
        }

        [Test]
        public void AGroupBuildsTeamBWithEachEnemysRankOnTheFloorAndCell()
        {
            var group = new EnemyGroup("g", GroupKind.Elite, GroupStage.Late, EnemyThreat.DivesBackLine, new[] { Placement("Paladin1", 2, 1, 3), Placement("Ranger1", 7, 5, 5) });

            TeamSetup team = group.BuildTeam(id => new UnitDefinition(id, 100, 10), 9);

            Assert.That(team.Placements.Count, Is.EqualTo(2));
            Assert.That(team.Placements[0].Definition.Name, Is.EqualTo("Paladin1"));
            Assert.That(team.Placements[0].Rank, Is.EqualTo(2));
            Assert.That(team.Placements[0].Cell, Is.EqualTo(new Cell(1, 3)));
            Assert.That(team.Placements[1].Definition.Name, Is.EqualTo("Ranger1"));
            Assert.That(team.Placements[1].Rank, Is.EqualTo(RunRules.EnemyLevelCap(9)), "rank 7 is held to the floor's level cap");
            Assert.That(team.Placements[1].Cell, Is.EqualTo(new Cell(5, 5)));
        }

        [Test]
        public void TheGroupCatalogFindsGroupsByIdAndPoolsThemByKindAndStage()
        {
            EnemyGroupCatalog groups = RunTestContent.Groups();

            Assert.That(groups.Find("mid-2").Stage, Is.EqualTo(GroupStage.Mid));
            Assert.That(groups.Find("nope"), Is.Null);
            Assert.That(groups.NormalGroups(GroupStage.Early).Count, Is.EqualTo(3));
            Assert.That(groups.NormalGroups(GroupStage.Late).Count, Is.EqualTo(3));
            Assert.That(groups.EliteGroups(GroupStage.Early).Count, Is.EqualTo(2));
            Assert.That(groups.EliteGroups(GroupStage.Late).Count, Is.EqualTo(2));
            Assert.That(groups.EliteGroups(GroupStage.Mid).Count, Is.EqualTo(0), "elites have no Mid pool");
            Assert.That(groups.BossGroups().Count, Is.EqualTo(1));
        }

        [Test]
        public void AnEliteGroupIsInTheEarlyOrTheLatePoolNeverMid()
        {
            Assert.DoesNotThrow(() => new EnemyGroup("e", GroupKind.Elite, GroupStage.Early, EnemyThreat.DivesBackLine, new[] { Placement() }));
            Assert.DoesNotThrow(() => new EnemyGroup("e", GroupKind.Elite, GroupStage.Late, EnemyThreat.DivesBackLine, new[] { Placement() }));
            Assert.Throws<ArgumentException>(() => new EnemyGroup("e", GroupKind.Elite, GroupStage.Mid, EnemyThreat.DivesBackLine, new[] { Placement() }));
        }

        [TestCase(4, GroupStage.Early)]
        [TestCase(8, GroupStage.Early)]
        [TestCase(9, GroupStage.Late)]
        [TestCase(12, GroupStage.Late)]
        public void AnEliteStopDrawsFromTheEarlyPoolUpToFloorEightAndTheLatePoolAfter(int floor, GroupStage pool)
        {
            Assert.That(RunRules.EliteStageOfFloor(floor), Is.EqualTo(pool));
        }

        [Test]
        public void TwoGroupsOrEventsWithOneIdAreRefused()
        {
            EnemyGroup group = new EnemyGroup("g", GroupKind.Normal, GroupStage.Early, EnemyThreat.DivesBackLine, new[] { Placement() });

            Assert.Throws<ArgumentException>(() => new EnemyGroupCatalog(new[] { group, group }));
            Assert.Throws<ArgumentException>(() => new EventCatalog(new[] { RunTestPlay.QuietEvent(), RunTestPlay.QuietEvent() }));
        }

        [Test]
        public void ARunNeedsEveryPoolItDrawsFrom()
        {
            UnitCatalog units = RunTestContent.TieredUnits();
            var events = new EventCatalog(RunTestContent.DefaultEvents());
            var all = new List<EnemyGroup>(RunTestContent.Groups().Groups);
            var withoutBoss = all.FindAll(g => g.Kind != GroupKind.Boss);
            var withoutEarlyElites = all.FindAll(g => g.Kind != GroupKind.Elite || g.Stage != GroupStage.Early);
            var withoutLateElites = all.FindAll(g => g.Kind != GroupKind.Elite || g.Stage != GroupStage.Late);

            Assert.DoesNotThrow(() => new RunContent(units, new EnemyGroupCatalog(all), events, RunTestContent.Gear()));
            Assert.Throws<ArgumentException>(() => new RunContent(units, new EnemyGroupCatalog(withoutBoss), events, RunTestContent.Gear()));
            Assert.Throws<ArgumentException>(() => new RunContent(units, new EnemyGroupCatalog(withoutEarlyElites), events, RunTestContent.Gear()));
            Assert.Throws<ArgumentException>(() => new RunContent(units, new EnemyGroupCatalog(withoutLateElites), events, RunTestContent.Gear()));
            Assert.Throws<ArgumentException>(() => new RunContent(units, new EnemyGroupCatalog(all), new EventCatalog(new EventDefinition[0]), RunTestContent.Gear()));
            foreach (GroupStage stage in Enum.GetValues(typeof(GroupStage)))
            {
                var withoutStage = all.FindAll(g => g.Kind != GroupKind.Normal || g.Stage != stage);
                Assert.Throws<ArgumentException>(() => new RunContent(units, new EnemyGroupCatalog(withoutStage), events, RunTestContent.Gear()), stage.ToString());
            }
        }

        [Test]
        public void AnEventNeedsTwoOrThreeChoices()
        {
            EventChoice choice = RunTestContent.Choice("a");

            Assert.Throws<ArgumentException>(() => new EventDefinition("e", "t", "x", new[] { choice }));
            Assert.DoesNotThrow(() => new EventDefinition("e", "t", "x", new[] { choice, choice }));
            Assert.DoesNotThrow(() => new EventDefinition("e", "t", "x", new[] { choice, choice, choice }));
            Assert.Throws<ArgumentException>(() => new EventDefinition("e", "t", "x", new[] { choice, choice, choice, choice }));
            Assert.Throws<ArgumentException>(() => new EventDefinition("", "t", "x", new[] { choice, choice }));
        }

        [Test]
        public void AChoiceSumsItsGoldAndHeartsAndGivesAtMostOneUnit()
        {
            EventChoice choice = RunTestContent.Choice("c", EventEffect.Gold(-5), EventEffect.Gold(2), EventEffect.Hearts(-1), EventEffect.RandomUnit(3));

            Assert.That(choice.GoldChange, Is.EqualTo(-3));
            Assert.That(choice.HeartsChange, Is.EqualTo(-1));
            Assert.That(choice.UnitRank, Is.EqualTo(3));
            Assert.That(RunTestContent.Choice("none").UnitRank, Is.EqualTo(0));
            Assert.Throws<ArgumentException>(() => RunTestContent.Choice("two", EventEffect.RandomUnit(1), EventEffect.RandomUnit(2)));
            Assert.Throws<ArgumentException>(() => RunTestContent.Choice(""));
        }

        [Test]
        public void NoChoiceGivesXpUntilCampsAndEventsDesignIt()
        {
            Assert.Throws<ArgumentException>(() => RunTestContent.Choice("study", EventEffect.Gold(-5), EventEffect.Xp(6)));
        }

        [Test]
        public void EffectsKeepTheirKindAndAmountAndRefuseNonsense()
        {
            Assert.That(EventEffect.Gold(-2).Kind, Is.EqualTo(EventEffectKind.Gold));
            Assert.That(EventEffect.Hearts(1).Amount, Is.EqualTo(1));
            Assert.That(EventEffect.Xp(4).Kind, Is.EqualTo(EventEffectKind.Xp));
            Assert.That(EventEffect.RandomUnit(2).Amount, Is.EqualTo(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => EventEffect.Xp(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => EventEffect.RandomUnit(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => EventEffect.RandomUnit(SimulationRules.MAX_RANK + 1));
        }

        [Test]
        public void AFightResultBecomesTheRunsOutcome()
        {
            UnitDefinition strong = new UnitDefinition("Strong", 1000, 500);
            UnitDefinition weak = new UnitDefinition("Weak", 10, 1);
            var nobody = new TeamSetup(new UnitPlacement[0]);

            Assert.That(FightOutcomes.Of(BattleEngine.Simulate(1, Alone(strong, 2), Alone(weak, 3))), Is.EqualTo(FightOutcome.Win));
            Assert.That(FightOutcomes.Of(BattleEngine.Simulate(1, Alone(weak, 2), Alone(strong, 3))), Is.EqualTo(FightOutcome.Loss));
            Assert.That(FightOutcomes.Of(BattleEngine.Simulate(1, nobody, nobody)), Is.EqualTo(FightOutcome.Loss), "a draw is a loss");
        }

        [Test]
        public void TwoSidesFallingToSuddenDeathOnTheSameTickIsALoss()
        {
            UnitDefinition wall = new UnitDefinition("Wall", 1000, 1, armor: 1000, attackRange: 6);

            BattleResult result = BattleEngine.Simulate(1, Alone(wall, 2), Alone(wall, 3));

            Assert.That(result.Winner, Is.EqualTo(BattleWinner.Draw));
            Assert.That(result.EndTick, Is.GreaterThan(SimulationRules.SUDDEN_DEATH_START_TICKS));
            Assert.That(FightOutcomes.Of(result), Is.EqualTo(FightOutcome.Loss));
        }

        private static TeamSetup Alone(UnitDefinition unit, int row)
        {
            return new TeamSetup(new[] { new UnitPlacement(unit, 1, new Cell(3, row)) });
        }
    }
}
