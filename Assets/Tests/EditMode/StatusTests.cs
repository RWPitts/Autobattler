using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    public class StatusTests
    {
        [Test]
        public void StunStopsAttacksForExactlyItsDurationButTheVictimStillGainsMana()
        {
            // The stunner only acts at tick 500 (long attack interval); by then the enemy's hits have filled its mana.
            var stun = new AbilityDefinition("Stun Shot", AbilityTargeting.CurrentTarget, AbilityEffect.Stun(100));
            var stunner = TestUnits.Melee(attackInterval: 1000, maxMana: 10, ability: stun);
            var harmless = new AbilityDefinition("Poke", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 1));
            var victim = TestUnits.Melee(maxMana: 1000, ability: harmless);
            var teamA = TeamOf(Place(stunner, 3, 2), Place(TestUnits.Melee(), 4, 2));
            var teamB = TeamOf(Place(victim, 3, 3));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(EventsOf(result, BattleEventType.StatusApplied, 2).Single().Tick, Is.EqualTo(500));
            Assert.That(EventsOf(result, BattleEventType.StatusEnded, 2).Single().Tick, Is.EqualTo(600));

            var attackTicks = EventsOf(result, BattleEventType.Attacked, 2).Select(e => e.Tick).ToList();
            Assert.That(attackTicks.Where(t => t > 500 && t <= 600), Is.Empty, "no attack while stunned");
            Assert.That(attackTicks.Contains(490), Is.True);
            Assert.That(attackTicks.Contains(601), Is.True, "acts again on the tick after the stun ends");

            // +10 for each attack and +5 for each hit taken, the 5 hits taken while stunned included.
            var hitTicks = EventsOf(result, BattleEventType.Damaged, 2).Select(e => e.Tick).ToList();
            Assert.That(hitTicks.Count(t => t > 500 && t <= 600), Is.EqualTo(5), "hits taken while stunned");
            Assert.That(result.Units[2].Mana, Is.EqualTo(attackTicks.Count * 10 + hitTicks.Count * 5));
        }

        [Test]
        public void RootStopsMovingForExactlyItsDurationAndDoesNotStack()
        {
            // The rooter casts every 40 ticks (ticks 30, 70, 110...) for 30 ticks, so the walker only gets
            // to move in the gaps: it is rooted on ticks 31-60 and 71-100.
            var root = new AbilityDefinition("Root Shot", AbilityTargeting.CurrentTarget, AbilityEffect.Root(30));
            var rooter = TestUnits.Shooter(maxMana: 10, ability: root);
            var walker = TestUnits.Melee(moveInterval: 20);

            BattleResult result = Fight(TeamOf(Place(rooter, 3, 0)), TeamOf(Place(walker, 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.StatusApplied, 1).Take(2).Select(e => e.Tick), Is.EqualTo(new[] { 30, 70 }));
            Assert.That(EventsOf(result, BattleEventType.StatusEnded, 1).Take(2).Select(e => e.Tick), Is.EqualTo(new[] { 60, 100 }));
            Assert.That(EventsOf(result, BattleEventType.Moved, 1).Select(e => e.Tick), Is.EqualTo(new[] { 0, 20, 61, 101 }));
        }

        [Test]
        public void RootedUnitsStillAttack()
        {
            var root = new AbilityDefinition("Root Shot", AbilityTargeting.CurrentTarget, AbilityEffect.Root(100));
            var rooter = TestUnits.Melee(maxMana: 10, ability: root);

            BattleResult result = Fight(TeamOf(Place(rooter, 3, 2)), TeamOf(Place(TestUnits.Melee(), 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.StatusApplied, 1).First().Tick, Is.EqualTo(30));
            Assert.That(EventsOf(result, BattleEventType.Attacked, 1).Any(e => e.Tick == 50 || e.Tick == 90), Is.True);
        }

        [Test]
        public void RootedUnitCannotLeapAwayFromWhereItStands()
        {
            // The diver's mana fills on tick 30 and it would leap on tick 50, but the rooter roots it on tick 30.
            var root = new AbilityDefinition("Root Shot", AbilityTargeting.CurrentTarget, AbilityEffect.Root(1000));
            var leap = new AbilityDefinition("Backline Leap", AbilityTargeting.EnemyBackline, AbilityEffect.Leap(), AbilityEffect.Damage(DamageType.Physical, 10));
            var rooter = TestUnits.Melee(maxMana: 10, ability: root);
            var diver = TestUnits.Melee(maxMana: 40, ability: leap);
            var teamA = TeamOf(Place(rooter, 3, 2), Place(TestUnits.Turret(), 0, 0));
            var teamB = TeamOf(Place(diver, 3, 3));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(EventsOf(result, BattleEventType.StatusApplied, 2).First().Tick, Is.EqualTo(30));
            Assert.That(EventsOf(result, BattleEventType.Cast, 2), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Moved, 2), Is.Empty);
        }
    }
}
