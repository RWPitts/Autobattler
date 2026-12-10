using System;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    public class FightEndTests
    {
        [Test]
        public void FightEndsWhenASideIsWipedOutAndTheOtherSideWins()
        {
            var strong = TestUnits.Melee(attackDamage: 500);
            var weak = TestUnits.Melee(maxHp: 100);

            BattleResult result = Fight(TeamOf(Place(strong, 3, 2)), TeamOf(Place(weak, 3, 3)));

            Assert.That(result.Winner, Is.EqualTo(BattleWinner.TeamA));
            Assert.That(result.EndTick, Is.EqualTo(10));
            Assert.That(EventsOf(result, BattleEventType.Died).Select(e => (e.Tick, e.UnitId)), Is.EqualTo(new[] { (10, 1) }));
            BattleEvent last = result.Events[result.Events.Count - 1];
            Assert.That(last.Type, Is.EqualTo(BattleEventType.FightEnded));
            Assert.That(last.Tick, Is.EqualTo(10));
            Assert.That(last.Winner, Is.EqualTo(BattleWinner.TeamA));
            Assert.That(result.Units[1].IsAlive, Is.False);
            Assert.That(result.Units[1].Hp, Is.EqualTo(0));
            Assert.That(result.Units[0].IsAlive, Is.True);
        }

        [Test]
        public void TeamBCanWinToo()
        {
            var weak = TestUnits.Melee(maxHp: 100);
            var strong = TestUnits.Melee(attackDamage: 500);

            BattleResult result = Fight(TeamOf(Place(weak, 3, 2)), TeamOf(Place(strong, 3, 3)));

            Assert.That(result.Winner, Is.EqualTo(BattleWinner.TeamB));
        }

        [Test]
        public void TwoUnitsCanKillEachOtherOnTheSameTick()
        {
            var glass = TestUnits.Melee(maxHp: 100, attackDamage: 500);

            BattleResult result = Fight(TeamOf(Place(glass, 3, 2)), TeamOf(Place(glass, 3, 3)));

            Assert.That(result.Winner, Is.EqualTo(BattleWinner.Draw));
            Assert.That(result.EndTick, Is.EqualTo(10));
            Assert.That(EventsOf(result, BattleEventType.Died).Select(e => e.Tick), Is.EqualTo(new[] { 10, 10 }));
        }

        [Test]
        public void FightsThatNobodyCanWinEndBySuddenDeathBeforeTheSafetyCap()
        {
            var wall = TestUnits.Melee(attackDamage: 1, armor: 1000);

            BattleResult result = Fight(TeamOf(Place(wall, 3, 2)), TeamOf(Place(wall, 3, 3)));

            Assert.That(SimulationRules.MAX_TICKS, Is.EqualTo(1200));
            Assert.That(result.Winner, Is.EqualTo(BattleWinner.Draw), "both walls fall on the same pulse");
            Assert.That(result.EndTick, Is.GreaterThan(SimulationRules.SUDDEN_DEATH_START_TICKS).And.LessThan(SimulationRules.MAX_TICKS));
            BattleEvent last = result.Events[result.Events.Count - 1];
            Assert.That(last.Type, Is.EqualTo(BattleEventType.FightEnded));
            Assert.That(last.Tick, Is.EqualTo(result.EndTick));
            Assert.That(result.Events.Max(e => e.Tick), Is.EqualTo(result.EndTick));
        }

        [Test]
        public void EmptyTeamsEndTheFightImmediately()
        {
            var empty = TeamOf();
            var oneInA = TeamOf(Place(TestUnits.Melee(), 3, 2));
            var oneInB = TeamOf(Place(TestUnits.Melee(), 3, 3));

            Assert.That(Fight(empty, oneInB).Winner, Is.EqualTo(BattleWinner.TeamB));
            Assert.That(Fight(oneInA, empty).Winner, Is.EqualTo(BattleWinner.TeamA));
            BattleResult bothEmpty = Fight(empty, empty);
            Assert.That(bothEmpty.Winner, Is.EqualTo(BattleWinner.Draw));
            Assert.That(bothEmpty.EndTick, Is.EqualTo(0));
        }

        [Test]
        public void EventsComeInTickOrderAndTheFightEndsExactlyOnce()
        {
            var random = new SeededRandom(11);
            BattleResult result = Fight(RandomTeam(random, 0, 6), RandomTeam(random, SimulationRules.ROWS_PER_TEAM, 6));

            for (int i = 1; i < result.Events.Count; i++)
            {
                Assert.That(result.Events[i].Tick, Is.GreaterThanOrEqualTo(result.Events[i - 1].Tick));
            }

            Assert.That(EventsOf(result, BattleEventType.FightEnded).Count, Is.EqualTo(1));
            Assert.That(result.Events[result.Events.Count - 1].Type, Is.EqualTo(BattleEventType.FightEnded));
        }

        [Test]
        public void UnitOutsideItsTeamsHalfIsRejected()
        {
            var unit = TestUnits.Melee();

            Assert.Throws<ArgumentException>(() => Fight(TeamOf(Place(unit, 3, 3)), TeamOf()));
            Assert.Throws<ArgumentException>(() => Fight(TeamOf(), TeamOf(Place(unit, 3, 2))));
            Assert.Throws<ArgumentException>(() => Fight(TeamOf(Place(unit, 7, 0)), TeamOf()));
        }

        [Test]
        public void TwoUnitsOnOneCellAreRejected()
        {
            var unit = TestUnits.Melee();

            Assert.Throws<ArgumentException>(() => Fight(TeamOf(Place(unit, 3, 2), Place(unit, 3, 2)), TeamOf()));
        }

        [Test]
        public void RankOutsideOneToTwentySevenIsRejected()
        {
            var unit = TestUnits.Melee();

            Assert.Throws<ArgumentOutOfRangeException>(() => Place(unit, 3, 2, rank: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Place(unit, 3, 2, rank: SimulationRules.MAX_RANK + 1));
        }
    }
}
