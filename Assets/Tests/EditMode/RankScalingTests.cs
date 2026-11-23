using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Ability damage and healing scale with the caster's rank like attack damage; durations and the leap do not.</summary>
    public class RankScalingTests
    {
        // 55 is not a multiple of 4, so ranks 2 and 3 (55 * 1.25 = 68.75, 55 * 1.5 = 82.5) also show the rounding down.
        [TestCase(1, 55)]
        [TestCase(2, 68)]
        [TestCase(3, 82)]
        [TestCase(9, 165)]
        public void SingleTargetAbilityDamageScalesWithRank(int rank, int expectedDamage)
        {
            var smash = new AbilityDefinition("Smash", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 55));
            var caster = TestUnits.Melee(maxMana: 10, ability: smash);

            BattleResult result = Fight(TeamOf(Place(caster, 3, 2, rank)), TeamOf(Place(TestUnits.Melee(), 3, 3)));

            BattleEvent cast = EventsOf(result, BattleEventType.Cast, 0).First();
            BattleEvent hit = EventsOf(result, BattleEventType.Damaged, 1).First(e => e.Tick == cast.Tick);
            Assert.That(hit.Amount, Is.EqualTo(expectedDamage));
            Assert.That(hit.IsCrit, Is.False, "abilities still can't crit");
        }

        [Test]
        public void AreaDamageScalesWithRankForEveryVictim()
        {
            var blast = new AbilityDefinition("Blast", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 55, 1));
            var caster = TestUnits.Shooter(maxMana: 10, ability: blast);
            var teamA = TeamOf(Place(caster, 3, 0, 2), Place(TestUnits.Melee(), 3, 2));
            var teamB = TeamOf(
                Place(TestUnits.Turret(), 3, 3),
                Place(TestUnits.Turret(), 4, 3),
                Place(TestUnits.Turret(), 3, 4),
                Place(TestUnits.Turret(), 5, 5));

            BattleResult result = Fight(teamA, teamB);

            BattleEvent cast = EventsOf(result, BattleEventType.Cast, 0).First();
            var hits = EventsOf(result, BattleEventType.Damaged).Where(e => e.Tick == cast.Tick && e.OtherUnitId == 0).ToList();
            Assert.That(hits.Select(e => e.UnitId), Is.EquivalentTo(new[] { 2, 3, 4 }));
            Assert.That(hits.Select(e => e.Amount), Has.All.EqualTo(68));
        }

        [TestCase(1, 55)]
        [TestCase(2, 68)]
        [TestCase(3, 82)]
        [TestCase(9, 165)]
        public void HealingScalesWithRank(int rank, int expectedHeal)
        {
            // The ally takes 1000 a hit, so there is always far more missing than the heal can restore.
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(55));
            var healer = TestUnits.Shooter(maxMana: 10, ability: mend);
            var teamA = TeamOf(Place(healer, 3, 0, rank), Place(TestUnits.Melee(), 6, 2));
            var teamB = TeamOf(Place(TestUnits.Turret(attackDamage: 1000), 6, 3));

            BattleResult result = Fight(teamA, teamB);

            BattleEvent heal = EventsOf(result, BattleEventType.Healed).First();
            Assert.That(heal.UnitId, Is.EqualTo(1));
            Assert.That(heal.Amount, Is.EqualTo(expectedHeal));
        }

        [Test]
        public void StunDurationDoesNotScaleWithRank()
        {
            var stun = new AbilityDefinition("Stun Shot", AbilityTargeting.CurrentTarget, AbilityEffect.Stun(10));
            var caster = TestUnits.Melee(maxMana: 10, ability: stun);

            BattleResult result = Fight(TeamOf(Place(caster, 3, 2, 9)), TeamOf(Place(TestUnits.Melee(), 3, 3)));

            BattleEvent applied = EventsOf(result, BattleEventType.StatusApplied, 1).First();
            BattleEvent ended = EventsOf(result, BattleEventType.StatusEnded, 1).First();
            Assert.That(applied.Amount, Is.EqualTo(10));
            Assert.That(ended.Tick - applied.Tick, Is.EqualTo(10));
        }

        [Test]
        public void LeapDamageScalesWithRankButTheLeapItselfDoesNotChange()
        {
            var leap = new AbilityDefinition("Backline Leap", AbilityTargeting.EnemyBackline,
                AbilityEffect.Leap(), AbilityEffect.Damage(DamageType.Physical, 120));
            var diver = TestUnits.Melee(maxMana: 30, ability: leap);
            var teamB = TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 2, 5));

            BattleResult result = Fight(TeamOf(Place(diver, 3, 2, 2)), teamB);

            BattleEvent cast = EventsOf(result, BattleEventType.Cast, 0).First();
            var moves = EventsOf(result, BattleEventType.Moved, 0);
            Assert.That(cast.Tick, Is.EqualTo(50), "same timing as a rank 1 diver");
            Assert.That(moves.Select(e => (e.Tick, e.To)), Is.EqualTo(new[] { (50, new Cell(1, 4)) }), "same landing cell");
            Assert.That(EventsOf(result, BattleEventType.Damaged, 2).First(e => e.Tick == 50 && e.OtherUnitId == 0).Amount, Is.EqualTo(150));
        }
    }
}
