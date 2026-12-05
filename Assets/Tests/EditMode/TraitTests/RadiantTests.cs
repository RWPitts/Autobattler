using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Radiant: once a second, allies near a Radiant unit heal a share of their max HP; (4) more, from 2 cells.</summary>
    public class RadiantTests
    {
        private const int SMALL_HEAL = TestUnits.BIG_HP * TraitRules.RADIANT_HEAL_PERCENT / 100;
        private const int FULL_HEAL = TestUnits.BIG_HP * TraitRules.RADIANT_FULL_HEAL_PERCENT / 100;

        private static UnitPlacement Hurt(string name, UnitOrigin origin, int column, int row)
        {
            return Place(Unit(name, origin), column, row).StartingAtHalfHp();
        }

        private static BattleResult FightWith(TeamSetup teamA)
        {
            return Fight(teamA, TeamOf(Place(ProtectionUnits.Hitter(1), 3, 5)));
        }

        [Test]
        public void TwoRadiantUnitsHealAnAllyNextToThemOnceASecond()
        {
            // The patient (id 1) stands between the two Radiant units: it still heals once a pulse, from the lower id.
            BattleResult result = FightWith(TeamA(UnitOrigin.Radiant, 0,
                Place(Unit("Sun", UnitOrigin.Radiant), 2, 0), Hurt("Patient", UnitOrigin.None, 3, 0), Place(Unit("Dawn", UnitOrigin.Radiant), 4, 0)));

            var heals = EventsOf(result, BattleEventType.Healed, 1).Take(3).ToList();

            Assert.That(heals.Select(e => e.Tick), Is.EqualTo(new[] { 20, 40, 60 }));
            Assert.That(heals.All(e => e.Amount == SMALL_HEAL && e.OtherUnitId == 0), Is.True);
        }

        [Test]
        public void ARadiantUnitHealsFromAnotherRadiantUnitButNeverFromItsOwnAura()
        {
            BattleResult result = FightWith(TeamA(UnitOrigin.Radiant, 0,
                Hurt("Sun", UnitOrigin.Radiant, 3, 0), Hurt("Dawn", UnitOrigin.Radiant, 4, 0), Hurt("Lone", UnitOrigin.Radiant, 6, 2)));

            Assert.That(EventsOf(result, BattleEventType.Healed, 0).First().OtherUnitId, Is.EqualTo(1));
            Assert.That(EventsOf(result, BattleEventType.Healed, 1).First().OtherUnitId, Is.EqualTo(0));
            Assert.That(EventsOf(result, BattleEventType.Healed, 2), Is.Empty, "no other Radiant unit stands next to it");
        }

        [Test]
        public void OneRadiantUnitHealsNobody()
        {
            BattleResult result = FightWith(TeamOf(Place(Unit("Sun", UnitOrigin.Radiant), 2, 0), Hurt("Patient", UnitOrigin.None, 3, 0)));

            Assert.That(EventsOf(result, BattleEventType.Healed), Is.Empty);
        }

        [Test]
        public void FourRadiantUnitsHealMoreFromTwoCellsAway()
        {
            BattleResult result = FightWith(TeamA(UnitOrigin.Radiant, 3, Place(Unit("Sun", UnitOrigin.Radiant), 3, 1), Hurt("Patient", UnitOrigin.None, 5, 1)));

            BattleEvent first = EventsOf(result, BattleEventType.Healed, 1).First();

            Assert.That(first.Tick, Is.EqualTo(TraitRules.RADIANT_PULSE_TICKS));
            Assert.That(first.Amount, Is.EqualTo(FULL_HEAL));
            Assert.That(first.OtherUnitId, Is.EqualTo(0));
        }

        [Test]
        public void ThreeRadiantUnitsKeepTheSmallAura()
        {
            BattleResult result = FightWith(TeamA(UnitOrigin.Radiant, 2,
                Place(Unit("Sun", UnitOrigin.Radiant), 3, 1), Hurt("Far", UnitOrigin.None, 5, 1), Hurt("Near", UnitOrigin.None, 4, 2)));

            Assert.That(EventsOf(result, BattleEventType.Healed, 1), Is.Empty, "two cells away is out of the small aura");
            Assert.That(EventsOf(result, BattleEventType.Healed, 2).First().Amount, Is.EqualTo(SMALL_HEAL));
        }
    }
}
