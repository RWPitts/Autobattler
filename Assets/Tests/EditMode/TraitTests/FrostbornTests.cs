using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Frostborn: an enemy that hits a Frostborn unit is Chilled (slower attacks); (4) the 3rd Chill in a row freezes it.</summary>
    public class FrostbornTests
    {
        private const int FROST = 0;

        /// <summary>Team A: a Frostborn unit right in front of the enemy hitter, plus fillers; the hitter is the first team B unit.</summary>
        private static BattleResult HitterOnFrost(int fillers, int hitterInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL, UnitOrigin frontOrigin = UnitOrigin.Frostborn)
        {
            var hitter = new UnitDefinition("Hitter", TestUnits.BIG_HP, 10, attackRange: 6, attackInterval: hitterInterval, critEvery: 0);
            return Fight(TeamA(UnitOrigin.Frostborn, fillers, Place(Unit("Ice", frontOrigin), 3, 2)), TeamOf(Place(hitter, 3, 3)));
        }

        private static int HitterId(int fillers) => 1 + fillers;

        [Test]
        public void TwoFrostbornUnitsChillTheEnemyThatHitsThem()
        {
            BattleResult result = HitterOnFrost(1);
            int hitter = HitterId(1);

            BattleEvent chill = EventsOf(result, BattleEventType.StatusApplied, hitter).First(e => e.Status == StatusKind.Chill);
            int firstHit = EventsOf(result, BattleEventType.Damaged, FROST).First().Tick;

            Assert.That(chill.Tick, Is.EqualTo(firstHit));
            Assert.That(chill.OtherUnitId, Is.EqualTo(FROST));
            Assert.That(chill.Amount, Is.EqualTo(TraitRules.CHILL_TICKS));
        }

        [Test]
        public void AChilledUnitAttacksSlower()
        {
            BattleResult result = HitterOnFrost(1);

            var attacks = EventsOf(result, BattleEventType.Attacked, HitterId(1)).Select(e => e.Tick).Take(5).ToList();
            int slowed = SimulationRules.DEFAULT_ATTACK_INTERVAL * (100 + TraitRules.CHILL_SLOW_PERCENT) / 100;

            // The first attack sets its cooldown before the Chill lands; every later one is chilled.
            Assert.That(attacks[1] - attacks[0], Is.EqualTo(SimulationRules.DEFAULT_ATTACK_INTERVAL));
            Assert.That(attacks.Skip(1).Zip(attacks.Skip(2), (a, b) => b - a), Is.All.EqualTo(slowed));
        }

        [Test]
        public void OneFrostbornUnitChillsNobody()
        {
            BattleResult result = HitterOnFrost(0);

            Assert.That(EventsOf(result, BattleEventType.Damaged, FROST), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Any(e => e.Status == StatusKind.Chill), Is.False);
        }

        [Test]
        public void AFrostbornTeamDoesNotChillForAUnitOfAnotherOrigin()
        {
            BattleResult result = HitterOnFrost(2, frontOrigin: UnitOrigin.None);

            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Any(e => e.Status == StatusKind.Chill), Is.False);
        }

        [Test]
        public void FourFrostbornUnitsFreezeOnTheThirdChillInARow()
        {
            BattleResult result = HitterOnFrost(3);
            int hitter = HitterId(3);

            var chills = EventsOf(result, BattleEventType.StatusApplied, hitter).Where(e => e.Status == StatusKind.Chill).Select(e => e.Tick).ToList();
            var freezes = EventsOf(result, BattleEventType.StatusApplied, hitter).Where(e => e.Status == StatusKind.Freeze).ToList();

            Assert.That(freezes.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(freezes[0].Tick, Is.EqualTo(chills[2]));
            Assert.That(freezes[0].Amount, Is.EqualTo(TraitRules.FROSTBORN_FREEZE_TICKS));
            Assert.That(freezes[0].OtherUnitId, Is.EqualTo(FROST));
            Assert.That(freezes[1].Tick, Is.EqualTo(chills[5]), "the count starts over after a freeze");
        }

        [Test]
        public void ThreeFrostbornUnitsNeverFreeze()
        {
            BattleResult result = HitterOnFrost(2);

            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Count(e => e.Status == StatusKind.Chill), Is.GreaterThan(3));
            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Any(e => e.Status == StatusKind.Freeze), Is.False);
        }

        [Test]
        public void ChillsThatWearOffBetweenHitsNeverFreeze()
        {
            // An attack every 4 seconds: each Chill (3 seconds) wears off before the next one lands, so the count starts over each time.
            BattleResult result = HitterOnFrost(3, hitterInterval: 80);

            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Count(e => e.Status == StatusKind.Chill), Is.GreaterThan(3));
            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Any(e => e.Status == StatusKind.Freeze), Is.False);
        }
    }
}
