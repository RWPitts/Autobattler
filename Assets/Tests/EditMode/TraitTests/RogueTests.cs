using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Rogue: a Rogue's first attack on each new target crits; from level 11 it is Stealthed after a kill and no enemy targets it.</summary>
    public class RogueTests
    {
        private const int SHIV = 0;

        private static UnitDefinition Shiv(int damage, int classId = ClassIds.ROGUE)
        {
            return ClassUnit("Shiv", classId, damage: damage, attackRange: 1);
        }

        /// <summary>The Rogue (id 0) kills the first enemy in its 3rd hit at the latest, then moves on to the second, next to it too.</summary>
        private static BattleResult TwoTargets(int classId = ClassIds.ROGUE)
        {
            return Fight(TeamOf(Place(Shiv(100, classId), 3, 2)), TeamOf(Place(Idle("First", maxHp: 250), 3, 3), Place(Idle("Second"), 4, 3)));
        }

        [Test]
        public void ARogueCritsTheFirstAttackOnEachNewTarget()
        {
            var hits = EventsOf(TwoTargets(), BattleEventType.Damaged).Where(e => e.OtherUnitId == SHIV).ToList();

            Assert.That(hits.Select(e => e.UnitId).Distinct().Count(), Is.EqualTo(2));
            Assert.That(hits.GroupBy(e => e.UnitId).All(g => g.First().IsCrit), Is.True);
            Assert.That(hits.Count(e => e.IsCrit), Is.EqualTo(2), "only the first on each");
        }

        [Test]
        public void AnEnemyTeamRogueCritsItsFirstAttack()
        {
            TeamSetup teamA = TeamOf(Place(Idle("First", maxHp: 250), 3, 2), Place(Idle("Second"), 4, 2));
            var hits = EventsOf(Fight(teamA, TeamOf(Place(Shiv(100), 3, 3))), BattleEventType.Damaged).Where(e => e.OtherUnitId == 2).ToList();

            Assert.That(hits.Count(e => e.IsCrit), Is.EqualTo(2), "the first on each of two targets");
        }

        [Test]
        public void AUnitOfAnotherClassDoesNotCritItsFirstAttack()
        {
            var hits = EventsOf(TwoTargets(UnitDefinition.NO_CLASS), BattleEventType.Damaged).Where(e => e.OtherUnitId == SHIV).ToList();

            Assert.That(hits, Is.Not.Empty);
            Assert.That(hits.Any(e => e.IsCrit), Is.False);
        }

        /// <summary>
        /// The Rogue (id 0) kills the victim (id 2) next to it at tick 10. A watcher (id 3) 3 cells away shoots at the nearest enemy
        /// every second (ticks 10, 30, ...); the Rogue's idle ally (id 1) is farther.
        /// </summary>
        private static BattleResult KillsWhileWatched(int level)
        {
            TeamSetup teamA = TeamOf(Place(Shiv(1000), 3, 2, level), Place(Idle("Ally"), 0, 0));
            TeamSetup teamB = TeamOf(Place(Idle("Victim", maxHp: 100), 3, 3), Place(Unit("Watcher", UnitOrigin.None), 3, 5));
            return Fight(teamA, teamB);
        }

        [Test]
        public void ALevelElevenRogueIsStealthedAfterAKillingBlow()
        {
            BattleResult result = KillsWhileWatched(UPGRADE_LEVEL);
            int victim = 2;

            BattleEvent stealth = EventsOf(result, BattleEventType.StatusApplied, SHIV).First(e => e.Status == StatusKind.Stealth);

            Assert.That(stealth.Tick, Is.EqualTo(EventsOf(result, BattleEventType.Died, victim).Single().Tick));
            Assert.That(stealth.Amount, Is.EqualTo(TraitRules.ROGUE_STEALTH_TICKS));
            Assert.That(stealth.OtherUnitId, Is.EqualTo(SHIV));
        }

        [Test]
        public void ALevelTenRogueIsNotStealthed()
        {
            BattleResult result = KillsWhileWatched(LEVEL_BELOW_UPGRADE);

            Assert.That(EventsOf(result, BattleEventType.Died, 2), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Where(e => e.Status == StatusKind.Stealth), Is.Empty);
        }

        [Test]
        public void AnEnemyAimingAtAStealthedRogueTurnsToAnotherTarget()
        {
            BattleResult result = KillsWhileWatched(UPGRADE_LEVEL);
            int watcher = 3;

            var shots = EventsOf(result, BattleEventType.Attacked, watcher).Take(2).ToList();

            Assert.That(shots.Select(e => e.Tick), Is.EqualTo(new[] { 10, 30 }));
            Assert.That(shots[0].OtherUnitId, Is.EqualTo(SHIV), "before the kill");
            Assert.That(shots[1].OtherUnitId, Is.Not.EqualTo(SHIV), "stealthed");
        }

        [Test]
        public void AnEnemyKeepsAimingAtARogueThatIsNotStealthed()
        {
            BattleResult result = KillsWhileWatched(LEVEL_BELOW_UPGRADE);
            int watcher = 3;

            var shots = EventsOf(result, BattleEventType.Attacked, watcher).Take(2).ToList();

            Assert.That(shots.All(e => e.OtherUnitId == SHIV), Is.True);
        }
    }
}
