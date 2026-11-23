using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    public class DamageTests
    {
        private const int NEUTRAL = SimulationRules.PERMILLE;

        [Test]
        public void ArmorReducesPhysicalDamageOnly()
        {
            Assert.That(DamageCalculator.Calculate(100, DamageType.Physical, false, NEUTRAL, 100, 0), Is.EqualTo(50));
            Assert.That(DamageCalculator.Calculate(100, DamageType.Physical, false, NEUTRAL, 0, 100), Is.EqualTo(100));
        }

        [Test]
        public void MagicResistReducesMagicDamageOnly()
        {
            Assert.That(DamageCalculator.Calculate(100, DamageType.Magic, false, NEUTRAL, 0, 100), Is.EqualTo(50));
            Assert.That(DamageCalculator.Calculate(100, DamageType.Magic, false, NEUTRAL, 100, 0), Is.EqualTo(100));
        }

        [Test]
        public void CritDealsOneAndAHalfTimesDamage()
        {
            Assert.That(DamageCalculator.Calculate(100, DamageType.Physical, true, NEUTRAL, 0, 0), Is.EqualTo(150));
        }

        [Test]
        public void CounterMultiplierScalesDamageInThousandths()
        {
            Assert.That(DamageCalculator.Calculate(100, DamageType.Physical, false, 1200, 0, 0), Is.EqualTo(120));
            Assert.That(DamageCalculator.Calculate(100, DamageType.Physical, false, 800, 0, 0), Is.EqualTo(80));
        }

        [Test]
        public void CritCounterAndArmorCombineInOrder()
        {
            // 100 -> crit 150 -> counter 180 -> armor 100 halves it to 90.
            Assert.That(DamageCalculator.Calculate(100, DamageType.Physical, true, 1200, 100, 0), Is.EqualTo(90));
        }

        [Test]
        public void DamageRoundsDown()
        {
            // 10 * 100 / 130 = 7.69...
            Assert.That(DamageCalculator.Calculate(10, DamageType.Physical, false, NEUTRAL, 30, 0), Is.EqualTo(7));
        }

        [Test]
        public void DamageIsAtLeastOne()
        {
            Assert.That(DamageCalculator.Calculate(1, DamageType.Physical, false, NEUTRAL, 1000, 0), Is.EqualTo(1));
            Assert.That(DamageCalculator.Calculate(5, DamageType.Magic, false, 100, 0, 5000), Is.EqualTo(1));
        }

        [Test]
        public void EveryFourthBasicAttackCrits()
        {
            var attacker = TestUnits.Melee(attackDamage: 100, critEvery: 4);
            var dummy = TestUnits.Melee();

            BattleResult result = Fight(TeamOf(Place(attacker, 3, 2)), TeamOf(Place(dummy, 3, 3)));

            var hits = EventsOf(result, BattleEventType.Damaged, 1).Where(e => e.OtherUnitId == 0).Take(8).ToList();
            Assert.That(hits.Select(e => e.IsCrit), Is.EqualTo(new[] { false, false, false, true, false, false, false, true }));
            Assert.That(hits.Select(e => e.Amount), Is.EqualTo(new[] { 100, 100, 100, 150, 100, 100, 100, 150 }));
        }

        [Test]
        public void CritEveryZeroNeverCrits()
        {
            var attacker = TestUnits.Melee(attackDamage: 100, critEvery: 0);

            BattleResult result = Fight(TeamOf(Place(attacker, 3, 2)), TeamOf(Place(TestUnits.Melee(), 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.Damaged, 1).Any(e => e.IsCrit), Is.False);
        }

        [Test]
        public void CounterTableChangesDamageInAFight()
        {
            var table = new CounterTable(new CounterRule(5, 6, 1200), new CounterRule(6, 5, 800));
            var attacker = TestUnits.Melee(attackDamage: 100, classId: 5);
            var defender = TestUnits.Melee(attackDamage: 100, classId: 6);

            BattleResult result = BattleEngine.Simulate(1, TeamOf(Place(attacker, 3, 2)), TeamOf(Place(defender, 3, 3)), table);

            Assert.That(EventsOf(result, BattleEventType.Damaged, 1)[0].Amount, Is.EqualTo(120));
            Assert.That(EventsOf(result, BattleEventType.Damaged, 0)[0].Amount, Is.EqualTo(80));
        }

        [Test]
        public void ArmorReducesPhysicalDamageInAFight()
        {
            var armored = TestUnits.Turret(armor: 100);
            var physical = TestUnits.Melee(attackDamage: 100);

            BattleResult result = Fight(TeamOf(Place(physical, 3, 2)), TeamOf(Place(armored, 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.Damaged, 1)[0].Amount, Is.EqualTo(50));
        }

        [TestCase(1, 1000, 100)]
        [TestCase(2, 1250, 125)]
        [TestCase(3, 1500, 150)]
        [TestCase(9, 3000, 300)]
        public void RanksScaleHpAndAttackDamage(int rank, int expectedMaxHp, int expectedDamage)
        {
            var scaled = TestUnits.Melee(maxHp: 1000, attackDamage: 100, critEvery: 0, armor: 0);

            BattleResult result = Fight(TeamOf(Place(scaled, 3, 2, rank)), TeamOf(Place(TestUnits.Melee(), 3, 3)));

            Assert.That(result.Units[0].MaxHp, Is.EqualTo(expectedMaxHp));
            Assert.That(EventsOf(result, BattleEventType.Damaged, 1)[0].Amount, Is.EqualTo(expectedDamage));
        }
    }
}
