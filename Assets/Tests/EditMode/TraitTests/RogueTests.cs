using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Rogue: a Rogue's first attack on each new target crits; (3) after a kill it is Stealthed and no enemy targets it.</summary>
    public class RogueTests
    {
        private const int SHIV = 0;

        private static UnitDefinition Shiv(int damage)
        {
            return ClassUnit("Shiv", ClassIds.ROGUE, damage: damage, attackRange: 1);
        }

        /// <summary>The Rogue (id 0) kills the first enemy in its 3rd hit at the latest, then moves on to the second, next to it too.</summary>
        private static BattleResult TwoTargets(int fillers)
        {
            return Fight(ClassTeam(ClassIds.ROGUE, fillers, Place(Shiv(100), 3, 2)), TeamOf(Place(Idle("First", maxHp: 250), 3, 3), Place(Idle("Second"), 4, 3)));
        }

        [Test]
        public void TwoRoguesCritTheFirstAttackOnEachNewTarget()
        {
            var hits = EventsOf(TwoTargets(1), BattleEventType.Damaged).Where(e => e.OtherUnitId == SHIV).ToList();

            Assert.That(hits.Select(e => e.UnitId).Distinct().Count(), Is.EqualTo(2));
            Assert.That(hits.GroupBy(e => e.UnitId).All(g => g.First().IsCrit), Is.True);
            Assert.That(hits.Count(e => e.IsCrit), Is.EqualTo(2), "only the first on each");
        }

        [Test]
        public void OneRogueDoesNotCritItsFirstAttack()
        {
            var hits = EventsOf(TwoTargets(0), BattleEventType.Damaged).Where(e => e.OtherUnitId == SHIV).ToList();

            Assert.That(hits, Is.Not.Empty);
            Assert.That(hits.Any(e => e.IsCrit), Is.False);
        }

        /// <summary>
        /// The Rogue (id 0) kills the victim next to it at tick 10. A watcher 3 cells away shoots at the nearest enemy every second
        /// (ticks 10, 30, ...); the Rogue's fillers are farther. Team B's ids follow team A's: the victim, then the watcher.
        /// </summary>
        private static BattleResult KillsWhileWatched(int fillers)
        {
            TeamSetup teamB = TeamOf(Place(Idle("Victim", maxHp: 100), 3, 3), Place(Unit("Watcher", UnitOrigin.None), 3, 5));
            return Fight(ClassTeam(ClassIds.ROGUE, fillers, Place(Shiv(1000), 3, 2)), teamB);
        }

        [Test]
        public void ThreeRoguesAreStealthedAfterAKillingBlow()
        {
            BattleResult result = KillsWhileWatched(2);
            int victim = 3;

            BattleEvent stealth = EventsOf(result, BattleEventType.StatusApplied, SHIV).First(e => e.Status == StatusKind.Stealth);

            Assert.That(stealth.Tick, Is.EqualTo(EventsOf(result, BattleEventType.Died, victim).Single().Tick));
            Assert.That(stealth.Amount, Is.EqualTo(TraitRules.ROGUE_STEALTH_TICKS));
            Assert.That(stealth.OtherUnitId, Is.EqualTo(SHIV));
        }

        [Test]
        public void TwoRoguesAreNotStealthed()
        {
            BattleResult result = KillsWhileWatched(1);

            Assert.That(EventsOf(result, BattleEventType.Died, 2), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Where(e => e.Status == StatusKind.Stealth), Is.Empty);
        }

        [Test]
        public void AnEnemyAimingAtAStealthedRogueTurnsToAnotherTarget()
        {
            BattleResult result = KillsWhileWatched(2);
            int watcher = 4;

            var shots = EventsOf(result, BattleEventType.Attacked, watcher).Take(2).ToList();

            Assert.That(shots.Select(e => e.Tick), Is.EqualTo(new[] { 10, 30 }));
            Assert.That(shots[0].OtherUnitId, Is.EqualTo(SHIV), "before the kill");
            Assert.That(shots[1].OtherUnitId, Is.Not.EqualTo(SHIV), "stealthed");
        }

        [Test]
        public void AnEnemyKeepsAimingAtARogueThatIsNotStealthed()
        {
            BattleResult result = KillsWhileWatched(1);
            int watcher = 3;

            var shots = EventsOf(result, BattleEventType.Attacked, watcher).Take(2).ToList();

            Assert.That(shots.All(e => e.OtherUnitId == SHIV), Is.True);
        }
    }
}
