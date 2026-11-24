using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ProtectionUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Shields: an absorb amount that takes damage before HP and fades after 4 seconds, and the abilities that give one.</summary>
    public class ShieldTests
    {
        private const int WARDER = 0;

        private static BattleResult WarderUnderFire(int enemyDamage, int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL, int rank = 1)
        {
            return Fight(TeamOf(Place(Warder(attackInterval: attackInterval), 3, 2, rank)), TeamOf(Place(Hitter(enemyDamage), 3, 3)));
        }

        private static int FirstShieldTick(BattleResult result)
        {
            return EventsOf(result, BattleEventType.ShieldApplied).First().Tick;
        }

        [Test]
        public void ASanctuaryShieldsTheCasterAndEveryAllyNextToItAndNoOneElse()
        {
            TeamSetup teamA = TeamOf(
                Place(Warder(), 3, 1),
                Place(TestUnits.Turret(), 4, 1),
                Place(TestUnits.Turret(), 2, 2),
                Place(TestUnits.Turret(), 0, 0));
            BattleResult result = Fight(teamA, TeamOf(Place(Hitter(1), 3, 3)));

            int firstCast = FirstShieldTick(result);
            var shielded = EventsOf(result, BattleEventType.ShieldApplied).Where(e => e.Tick == firstCast).ToList();

            Assert.That(shielded.Select(e => e.UnitId), Is.EqualTo(new[] { 0, 1, 2 }), "the caster, the ally beside it and the one diagonal to it");
            Assert.That(shielded.All(e => e.OtherUnitId == 0 && e.Amount == SHIELD), Is.True);
        }

        [Test]
        public void ABlessingShieldsTheMostHurtAlly()
        {
            TeamSetup teamA = TeamOf(Place(Warder(Blessing()), 3, 0), Place(new UnitDefinition("Tank", 1000, 1, attackRange: 6, critEvery: 0), 3, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(Hitter(30), 3, 3)));

            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied).First();

            Assert.That(shield.UnitId, Is.EqualTo(1), "the tank, who is being hit");
            Assert.That(shield.OtherUnitId, Is.EqualTo(0));
            Assert.That(shield.Amount, Is.EqualTo(SHIELD));
        }

        [Test]
        public void AShieldTakesDamageBeforeHp()
        {
            // The warder casts every other attack, so its shield (70 a cast) always outlasts the 30 damage a hit does.
            BattleResult result = WarderUnderFire(30);

            int castTick = FirstShieldTick(result);
            var later = EventsOf(result, BattleEventType.Damaged, WARDER).Where(e => e.Tick > castTick).ToList();

            Assert.That(later.Count, Is.GreaterThan(3));
            Assert.That(later.All(e => e.Absorbed == e.Amount), Is.True, "every hit under the shield was taken by the shield");
            Assert.That(EventsOf(result, BattleEventType.Damaged, WARDER).Where(e => e.Tick < castTick).All(e => e.Absorbed == 0), Is.True);
        }

        [Test]
        public void AHitBiggerThanTheShieldSpendsItAndTheRestHurts()
        {
            BattleResult result = WarderUnderFire(100);

            var spent = EventsOf(result, BattleEventType.Damaged, WARDER).Where(e => e.Absorbed == SHIELD).ToList();

            Assert.That(spent, Is.Not.Empty);
            Assert.That(spent.All(e => e.Amount == 100), Is.True, "the Amount is the whole hit; 30 of it was HP");
        }

        [Test]
        public void AShieldFadesFourSecondsAfterItWasGiven()
        {
            // A long attack interval makes the warder cast once (at tick 200) and then wait; the enemy's 1 damage hits keep the shield mostly unspent.
            BattleResult result = WarderUnderFire(1, attackInterval: 400);

            int castTick = FirstShieldTick(result);
            BattleEvent faded = EventsOf(result, BattleEventType.ShieldEnded, WARDER).First();
            int absorbedBefore = EventsOf(result, BattleEventType.Damaged, WARDER)
                .Where(e => e.Tick > castTick && e.Tick <= faded.Tick).Sum(e => e.Absorbed);

            Assert.That(faded.Tick, Is.EqualTo(castTick + SimulationRules.SHIELD_TICKS));
            Assert.That(faded.Amount, Is.EqualTo(SHIELD - absorbedBefore), "what the shield still held when it faded");
            Assert.That(faded.Amount, Is.GreaterThan(0));
            Assert.That(EventsOf(result, BattleEventType.Damaged, WARDER).Where(e => e.Tick > faded.Tick && e.Tick < castTick + 300).All(e => e.Absorbed == 0), Is.True);
        }

        [Test]
        public void ShieldStrengthScalesWithTheCastersRank()
        {
            BattleResult result = WarderUnderFire(1, rank: 5);

            Assert.That(EventsOf(result, BattleEventType.ShieldApplied).First().Amount, Is.EqualTo(SimulationRules.ScaleByRank(SHIELD, 5)));
        }

        [Test]
        public void ShieldsGivenInTurnAddUp()
        {
            // The warder casts at ticks 30 and 70; the enemy's first and only early hit is a huge one at tick 100, which empties both shields at once.
            var slow = new UnitDefinition("Slow", TestUnits.BIG_HP, 1000, attackRange: 6, attackInterval: 200, critEvery: 0);
            BattleResult result = Fight(TeamOf(Place(Warder(), 3, 2)), TeamOf(Place(slow, 3, 3)));

            BattleEvent hit = EventsOf(result, BattleEventType.Damaged, WARDER).First(e => e.Amount >= 1000);

            Assert.That(EventsOf(result, BattleEventType.ShieldApplied, WARDER).Take(2).Select(e => e.Tick), Is.EqualTo(new[] { 30, 70 }));
            Assert.That(hit.Tick, Is.EqualTo(100));
            Assert.That(hit.Absorbed, Is.EqualTo(2 * SHIELD));
        }

        [Test]
        public void ARecastBeforeTheShieldFadesGivesItFourFreshSeconds()
        {
            BattleResult result = WarderUnderFire(1);

            var casts = EventsOf(result, BattleEventType.ShieldApplied, WARDER).Select(e => e.Tick).ToList();

            Assert.That(casts[1] - casts[0], Is.LessThan(SimulationRules.SHIELD_TICKS), "the warder casts again while its shield still stands");
            Assert.That(EventsOf(result, BattleEventType.ShieldEnded, WARDER).Any(e => e.Tick < 300), Is.False, "so the shield is renewed and never fades");
        }

        [Test]
        public void TheRecapCreditsTheDamageAShieldTookToTheUnitThatGaveIt()
        {
            TeamSetup teamA = TeamOf(Place(Warder(Blessing()), 3, 0), Place(new UnitDefinition("Tank", 1000, 1, attackRange: 6, critEvery: 0), 3, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(Hitter(30), 3, 3)));

            FightRecap recap = FightRecap.Build(result);
            int absorbed = EventsOf(result, BattleEventType.Damaged, 1).Sum(e => e.Absorbed);
            UnitRecap acolyte = recap.TeamA.First(unit => unit.Id == 0);
            UnitRecap tank = recap.TeamA.First(unit => unit.Id == 1);

            Assert.That(absorbed, Is.GreaterThan(0));
            Assert.That(acolyte.HealingDone, Is.EqualTo(absorbed));
            Assert.That(tank.DamageTaken, Is.EqualTo(EventsOf(result, BattleEventType.Damaged, 1).Sum(e => e.Amount)), "damage taken counts the part the shield took");
        }

        [Test]
        public void ShieldAbilitiesNeedAnAllyTargeting()
        {
            Assert.Throws<System.ArgumentException>(() => new AbilityDefinition("Bad", AbilityTargeting.CurrentTarget, AbilityEffect.Shield(10)));
            Assert.Throws<System.ArgumentException>(() => new AbilityDefinition("Bad", AbilityTargeting.SelfAndAdjacentAllies, AbilityEffect.Damage(DamageType.Physical, 10)));
        }

        [Test]
        public void AShieldFightPlaysOutTheSameEveryTime()
        {
            uint first = EventHash.Compute(WarderUnderFire(30).Events);

            Assert.That(EventHash.Compute(WarderUnderFire(30).Events), Is.EqualTo(first));
        }
    }
}
