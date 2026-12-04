using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ProtectionUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Sudden death: from 30 seconds, once a second, every living unit loses 2% of its max HP, 2% more each second, at least
    /// 1 HP. It goes straight to HP (no armor, magic resist or shield), is not a hit (no Thorns, no mana), and ends fights
    /// that would otherwise stall.
    /// </summary>
    public class SuddenDeathTests
    {
        private const int START = SimulationRules.SUDDEN_DEATH_START_TICKS;
        private const int SECOND = SimulationRules.TICKS_PER_SECOND;

        /// <summary>Two units that barely hurt each other: only sudden death can end their fight.</summary>
        private static BattleResult WallFight(UnitDefinition wallA, UnitDefinition wallB)
        {
            return Fight(TeamOf(Place(wallA, 3, 2)), TeamOf(Place(wallB, 3, 3)));
        }

        private static UnitDefinition Wall(int maxHp = 1000, int armor = 1000)
        {
            return TestUnits.Turret(maxHp: maxHp, armor: armor);
        }

        [TestCase(0, 0)]
        [TestCase(START - 1, 0)]
        [TestCase(START, 2)]
        [TestCase(START + 1, 0)]
        [TestCase(START + SECOND - 1, 0)]
        [TestCase(START + SECOND, 4)]
        [TestCase(START + 9 * SECOND, 20)]
        public void ThePulsesComeOnceASecondFromThirtySecondsAndGrowByTwoPercent(int tick, int percent)
        {
            Assert.That(SimulationRules.SuddenDeathPercent(tick), Is.EqualTo(percent));
        }

        [Test]
        public void APulseTakesAtLeastOneHp()
        {
            Assert.That(SimulationRules.SuddenDeathDamage(10, 2), Is.EqualTo(1));
            Assert.That(SimulationRules.SuddenDeathDamage(1000, 6), Is.EqualTo(60));
        }

        [Test]
        public void NothingHappensBeforeThirtySecondsThenEveryLivingUnitLosesAGrowingShareOfItsMaxHp()
        {
            BattleResult result = WallFight(Wall(maxHp: 1000), Wall(maxHp: 2000));

            var pulses = EventsOf(result, BattleEventType.SuddenDeath);
            Assert.That(pulses.Min(e => e.Tick), Is.EqualTo(START));
            Assert.That(pulses.Where(e => e.UnitId == 0).Take(3).Select(e => (e.Tick, e.Amount)), Is.EqualTo(new[] { (START, 20), (START + SECOND, 40), (START + 2 * SECOND, 60) }));
            Assert.That(pulses.Where(e => e.UnitId == 1).Take(3).Select(e => e.Amount), Is.EqualTo(new[] { 40, 80, 120 }));
            Assert.That(pulses.All(e => e.OtherUnitId == BattleEvent.NO_UNIT && e.Absorbed == 0), Is.True);
        }

        [Test]
        public void SuddenDeathEndsAFightOfUnitsThatCantHurtEachOther()
        {
            BattleResult result = WallFight(Wall(maxHp: 1000), Wall(maxHp: 1000));

            Assert.That(result.EndTick, Is.GreaterThan(START));
            Assert.That(result.EndTick, Is.LessThan(SimulationRules.MAX_TICKS));
            Assert.That(result.Units.All(u => !u.IsAlive), Is.True, "the same share of the same HP: both fall on the same pulse");
            Assert.That(result.Winner, Is.EqualTo(BattleWinner.Draw));
            Assert.That(EventsOf(result, BattleEventType.Died).Select(e => e.Tick), Is.All.EqualTo(result.EndTick));
        }

        [Test]
        public void SuddenDeathEndsAStalemateOfTanksAndHealers()
        {
            TeamSetup team = TeamOf(Place(Wall(maxHp: 5000), 3, 2), Place(Mender(), 3, 0));

            BattleResult result = Fight(team, Mirror(team));

            Assert.That(EventsOf(result, BattleEventType.Healed), Is.Not.Empty, "the menders keep healing");
            Assert.That(result.EndTick, Is.GreaterThan(START));
            Assert.That(result.EndTick, Is.LessThan(SimulationRules.MAX_TICKS));
        }

        [Test]
        public void SuddenDeathIgnoresArmorAndShields()
        {
            // The Warder shields itself again and again; the wall has armor and magic resist far above anything a hit gets through.
            UnitDefinition armored = new UnitDefinition("Armored", 1000, 1, armor: 1000, magicResist: 1000, attackRange: 6, critEvery: 0);
            BattleResult result = Fight(TeamOf(Place(Warder(attackInterval: 10), 3, 0)), TeamOf(Place(armored, 3, 5)));

            int shieldedAt = EventsOf(result, BattleEventType.ShieldApplied, 0).Where(e => e.Tick <= START).Max(e => e.Tick);
            Assert.That(START - shieldedAt, Is.LessThan(SimulationRules.SHIELD_TICKS), "the Warder still has a shield at the first pulse");
            BattleEvent warderPulse = EventsOf(result, BattleEventType.SuddenDeath, 0).First();
            Assert.That(warderPulse.Amount, Is.EqualTo(TestUnits.BIG_HP * 2 / 100));
            Assert.That(EventsOf(result, BattleEventType.SuddenDeath, 1).First().Amount, Is.EqualTo(20));
        }

        [Test]
        public void SuddenDeathIsNotAHitSoThornsDontAnswerIt()
        {
            // The Thorny unit is only ever shot from range, so any Thorns damage would come from sudden death.
            BattleResult result = Fight(TeamOf(Place(Thorny(), 3, 0)), TeamOf(Place(Warder(), 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.SuddenDeath, 0), Is.Not.Empty);
            Assert.That(result.Events.Any(e => e.Type == BattleEventType.Damaged && e.IsThorns), Is.False);
        }
    }
}
