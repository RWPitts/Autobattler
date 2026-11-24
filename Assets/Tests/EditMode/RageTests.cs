using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ProtectionUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Rage: below half HP, the unit attacks twice as fast and heals for 25% of its basic-attack damage.</summary>
    public class RageTests
    {
        private const int BERSERKER = 0;

        /// <summary>
        /// The enemy hits for 30 at ticks 10, 30, 50 and so on: 100 HP becomes 70, then 40 (below half) on tick 30. A mender, when there
        /// is one, casts its 80 heal on tick 50, after the third hit.
        /// </summary>
        private static BattleResult BerserkerInAFight(UnitPassive passive = UnitPassive.Rage, bool withMender = false)
        {
            var enemy = new UnitDefinition("Enemy", TestUnits.BIG_HP, 30, critEvery: 0);
            TeamSetup teamA = withMender
                ? TeamOf(Place(Berserker(passive), 3, 2), Place(Mender(heal: 80, maxMana: 20), 3, 0))
                : TeamOf(Place(Berserker(passive), 3, 2));
            return Fight(teamA, TeamOf(Place(enemy, 3, 3)));
        }

        [Test]
        public void TheUnitStartsToRageWhenItDropsBelowHalfHp()
        {
            BattleResult result = BerserkerInAFight();

            Assert.That(EventsOf(result, BattleEventType.RageStarted, BERSERKER).First().Tick, Is.EqualTo(30));
        }

        [Test]
        public void ARagingUnitAttacksTwiceAsFast()
        {
            BattleResult result = BerserkerInAFight();

            var ticks = EventsOf(result, BattleEventType.Attacked, BERSERKER).Select(e => e.Tick).ToList();

            Assert.That(ticks.Take(3), Is.EqualTo(new[] { 10, 30, 50 }), "one attack a second until the rage starts");
            var gaps = ticks.Skip(2).Zip(ticks.Skip(3), (a, b) => b - a).ToList();
            Assert.That(gaps, Is.Not.Empty);
            Assert.That(gaps.All(gap => gap == SimulationRules.DEFAULT_ATTACK_INTERVAL / 2), Is.True, "then one every half second");
        }

        [Test]
        public void ARagingUnitHealsAQuarterOfTheDamageItsBasicAttacksDeal()
        {
            BattleResult result = BerserkerInAFight();

            var heals = EventsOf(result, BattleEventType.Healed, BERSERKER).ToList();

            Assert.That(heals, Is.Not.Empty);
            Assert.That(heals.All(e => e.OtherUnitId == BERSERKER && e.Amount == 20 * SimulationRules.RAGE_HEAL_PERCENT / 100), Is.True, "20 damage, so 5 HP back");
            Assert.That(heals.Min(e => e.Tick), Is.GreaterThan(30), "nothing is healed before the rage starts");
        }

        [Test]
        public void TheRageEndsWhenTheUnitIsHealedBackToHalf()
        {
            BattleResult result = BerserkerInAFight(withMender: true);

            int started = EventsOf(result, BattleEventType.RageStarted, BERSERKER).First().Tick;

            Assert.That(EventsOf(result, BattleEventType.RageEnded, BERSERKER).Any(e => e.Tick > started), Is.True);
        }

        [Test]
        public void AUnitWithoutRageNeitherSpeedsUpNorHeals()
        {
            BattleResult result = BerserkerInAFight(UnitPassive.None);

            var ticks = EventsOf(result, BattleEventType.Attacked, BERSERKER).Select(e => e.Tick).ToList();

            Assert.That(EventsOf(result, BattleEventType.RageStarted), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Healed, BERSERKER), Is.Empty);
            Assert.That(ticks.Zip(ticks.Skip(1), (a, b) => b - a).All(gap => gap == SimulationRules.DEFAULT_ATTACK_INTERVAL), Is.True);
        }

        [Test]
        public void ARageFightPlaysOutTheSameEveryTime()
        {
            uint first = EventHash.Compute(BerserkerInAFight(withMender: true).Events);

            Assert.That(EventHash.Compute(BerserkerInAFight(withMender: true).Events), Is.EqualTo(first));
        }
    }
}
