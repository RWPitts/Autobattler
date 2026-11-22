using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    public class AbilityTests
    {
        private static AbilityDefinition Smash(int damage)
        {
            return new AbilityDefinition("Smash", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, damage));
        }

        private static AbilityDefinition StunShot(int ticks)
        {
            return new AbilityDefinition("Stun Shot", AbilityTargeting.CurrentTarget, AbilityEffect.Stun(ticks));
        }

        private static AbilityDefinition BacklineLeap()
        {
            return new AbilityDefinition("Backline Leap", AbilityTargeting.EnemyBackline,
                AbilityEffect.Leap(), AbilityEffect.Damage(DamageType.Physical, 120));
        }

        [Test]
        public void ManaFromAttacksAndHitsFillsThenCastsInsteadOfAttackingAndResets()
        {
            // Each 20 ticks the caster gains 10 for its attack and 5 for the hit it takes: 15, 30, 45 (full at 40),
            // so it casts on its fourth action (tick 70). The cast resets mana, so the next cast is four actions later.
            var caster = TestUnits.Melee(maxMana: 40, ability: Smash(50));
            BattleResult result = Fight(TeamOf(Place(caster, 3, 2)), TeamOf(Place(TestUnits.Melee(), 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.Cast, 0).Select(e => e.Tick).Take(2), Is.EqualTo(new[] { 70, 150 }));
            Assert.That(EventsOf(result, BattleEventType.Attacked, 0).Select(e => e.Tick).Take(7),
                Is.EqualTo(new[] { 10, 30, 50, 90, 110, 130, 170 }));
        }

        [Test]
        public void CastEffectsDamageTheTarget()
        {
            var caster = TestUnits.Melee(maxMana: 10, ability: Smash(50), armor: 0);
            BattleResult result = Fight(TeamOf(Place(caster, 3, 2)), TeamOf(Place(TestUnits.Melee(armor: 100), 3, 3)));

            BattleEvent cast = EventsOf(result, BattleEventType.Cast, 0).First();
            BattleEvent hit = EventsOf(result, BattleEventType.Damaged, 1).First(e => e.Tick == cast.Tick);
            Assert.That(cast.OtherUnitId, Is.EqualTo(1));
            Assert.That(hit.Amount, Is.EqualTo(25), "armor 100 halves the 50 damage");
            Assert.That(hit.IsCrit, Is.False);
        }

        [Test]
        public void AreaDamageHitsEnemiesWithinTheRadiusOfTheTargetOnly()
        {
            var blast = new AbilityDefinition("Blast", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 90, 1));
            var caster = TestUnits.Shooter(maxMana: 10, ability: blast);
            var teamA = TeamOf(Place(caster, 3, 0), Place(TestUnits.Melee(), 3, 2));
            var teamB = TeamOf(
                Place(TestUnits.Turret(), 3, 3),
                Place(TestUnits.Turret(), 4, 3),
                Place(TestUnits.Turret(), 3, 4),
                Place(TestUnits.Turret(), 5, 5));

            BattleResult result = Fight(teamA, teamB);

            BattleEvent cast = EventsOf(result, BattleEventType.Cast, 0).First();
            Assert.That(cast.OtherUnitId, Is.EqualTo(2), "the nearest enemy, lowest column on the tie");
            var victims = EventsOf(result, BattleEventType.Damaged)
                .Where(e => e.Tick == cast.Tick && e.OtherUnitId == 0 && e.Amount == 90)
                .Select(e => e.UnitId);
            Assert.That(victims, Is.EquivalentTo(new[] { 2, 3, 4 }), "not the unit 2 cells away, and not the ally next to the target");
        }

        [Test]
        public void HealerHealsTheMostHurtAllyAndNeverBeyondMaxHp()
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(100));
            var teamA = TeamOf(
                Place(TestUnits.Shooter(maxMana: 10, ability: mend), 3, 0),
                Place(TestUnits.Melee(maxHp: 1000), 6, 2),
                Place(TestUnits.Melee(maxHp: 1000), 0, 2));
            var teamB = TeamOf(
                Place(TestUnits.Turret(attackDamage: 30), 6, 3),
                Place(TestUnits.Turret(attackDamage: 10), 0, 3));

            BattleResult result = Fight(teamA, teamB);

            BattleEvent heal = EventsOf(result, BattleEventType.Healed).First();
            Assert.That(heal.Tick, Is.EqualTo(30));
            Assert.That(heal.UnitId, Is.EqualTo(1), "the ally taking 30 a hit is more hurt than the one taking 10");
            Assert.That(heal.OtherUnitId, Is.EqualTo(0));
            Assert.That(heal.Amount, Is.EqualTo(60), "damage lands first: 60 missing, so only 60 of the 100 is restored");
        }

        [Test]
        public void HealerWithNobodyHurtAttacksInsteadOfCasting()
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(100));
            var healer = TestUnits.Shooter(maxMana: 10, ability: mend);
            // The only enemy is out of reach of everyone's damage, so nobody is ever hurt.
            var enemy = new UnitDefinition("Sleeper", maxHp: TestUnits.BIG_HP, attackDamage: 1, attackInterval: 100000);

            BattleResult result = Fight(TeamOf(Place(healer, 3, 0)), TeamOf(Place(enemy, 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.Cast, 0), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Attacked, 0).Count, Is.GreaterThan(10));
            Assert.That(result.Units[0].Mana, Is.EqualTo(10));
        }

        [Test]
        public void LeapLandsOnTheNearestFreeCellNextToTheBacklineEnemy()
        {
            // Mana: 20 after tick 10 (an attack and two hits), full after tick 30, so it leaps on tick 50 and
            // attacks again on tick 70.
            var diver = TestUnits.Melee(maxMana: 30, ability: BacklineLeap());
            var teamA = TeamOf(Place(diver, 3, 2));
            var teamB = TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 2, 5));

            BattleResult result = Fight(teamA, teamB);

            BattleEvent cast = EventsOf(result, BattleEventType.Cast, 0).First();
            Assert.That(cast.Tick, Is.EqualTo(50));
            Assert.That(cast.OtherUnitId, Is.EqualTo(2), "the enemy in the back-most row");

            var moves = EventsOf(result, BattleEventType.Moved, 0);
            Assert.That(moves.Count, Is.EqualTo(1), "it only leaps once: the second cast finds it already adjacent");
            Assert.That(moves[0].Tick, Is.EqualTo(50));
            Assert.That(moves[0].From, Is.EqualTo(new Cell(3, 2)));
            Assert.That(moves[0].To, Is.EqualTo(new Cell(1, 4)), "(1,4) is 2 away; the first of the equally near cells in neighbour order");

            Assert.That(EventsOf(result, BattleEventType.Damaged, 2).First(e => e.Tick == 50 && e.OtherUnitId == 0).Amount, Is.EqualTo(120));
            Assert.That(EventsOf(result, BattleEventType.Attacked, 0).First(e => e.Tick > 50).OtherUnitId, Is.EqualTo(2), "the leap retargets");
        }

        [Test]
        public void LeapFallsBackToANormalAttackWhenNoCellNextToTheTargetIsFree()
        {
            var diver = TestUnits.Melee(maxMana: 10, ability: BacklineLeap());
            var teamA = TeamOf(Place(diver, 0, 2));
            var teamB = TeamOf(
                Place(TestUnits.Turret(), 0, 5),
                Place(TestUnits.Turret(), 1, 5),
                Place(TestUnits.Turret(), 0, 4),
                Place(TestUnits.Turret(), 1, 4));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(EventsOf(result, BattleEventType.Cast, 0), Is.Empty, "the corner target is boxed in");
            Assert.That(EventsOf(result, BattleEventType.Attacked, 0).Any(e => e.Tick >= 30), Is.True, "it keeps attacking normally");
            Assert.That(result.Units[0].Mana, Is.EqualTo(10), "an unspent cast keeps its mana");
        }

        [Test]
        public void AbilityOverrideReplacesTheDefinitionsAbility()
        {
            var unit = TestUnits.Melee(maxMana: 10, ability: StunShot(10));
            var teamA = TeamOf(Place(unit, 3, 2, abilityOverride: StunShot(77)));

            BattleResult result = Fight(teamA, TeamOf(Place(TestUnits.Melee(), 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.StatusApplied, 1).First().Amount, Is.EqualTo(77));
        }

        [Test]
        public void AbilityOverrideGivesAnAbilityToAUnitWithoutOne()
        {
            var unit = TestUnits.Melee(maxMana: 10);
            var teamA = TeamOf(Place(unit, 3, 2, abilityOverride: StunShot(10)));

            BattleResult result = Fight(teamA, TeamOf(Place(TestUnits.Melee(), 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.Cast, 0), Is.Not.Empty);
        }
    }
}
