using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Cleric: a Cleric's move overheal becomes a shield on the healed ally; (3) it also heals the next most-hurt ally.</summary>
    public class ClericTests
    {
        private const int HEAL = 200;
        private const int MENDER = 0;
        private const int PATIENT = 1;
        private const int OTHER = 2;

        /// <summary>Its first attack (tick 10) fills its mana, and it heals the most-hurt ally at its next action (tick 30).</summary>
        private static UnitDefinition Mender(bool hasQuickeningRider = false)
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(HEAL));
            return ClassUnit("Mender", ClassIds.CLERIC, ability: hasQuickeningRider ? mend.WithRider(AbilityRider.Quickening, 0) : mend, maxMana: 10);
        }

        /// <summary>
        /// The Mender heals the patient (50 of 100 HP, in front, so it wins the tie with the other ally) for 200, 150 past full. The
        /// other ally is at 500 of 1000 HP.
        /// </summary>
        private static BattleResult MenderHeals(int fillers, bool hasQuickeningRider = false)
        {
            TeamSetup teamA = ClassTeam(ClassIds.CLERIC, fillers, Place(Mender(hasQuickeningRider), 3, 1),
                Place(ClassUnit("Patient", UnitDefinition.NO_CLASS, maxHp: 100), 4, 2).StartingAtHalfHp(),
                Place(ClassUnit("Other", UnitDefinition.NO_CLASS, maxHp: 1000), 5, 0).StartingAtHalfHp());
            return Fight(teamA, TeamOf(Place(Idle("Foe"), 3, 5)));
        }

        private static BattleEvent FirstHeal(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Healed, PATIENT).First();
        }

        [Test]
        public void TwoClericsTurnTheMovesOverhealIntoAShield()
        {
            BattleResult result = MenderHeals(1);
            BattleEvent heal = FirstHeal(result);

            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, PATIENT).First();

            Assert.That(heal.OtherUnitId, Is.EqualTo(MENDER));
            Assert.That(shield.Tick, Is.EqualTo(heal.Tick));
            Assert.That(shield.Amount, Is.EqualTo(HEAL - heal.Amount));
            Assert.That(shield.OtherUnitId, Is.EqualTo(MENDER));
        }

        [Test]
        public void OneClericsOverhealIsLost()
        {
            BattleResult result = MenderHeals(0);

            Assert.That(EventsOf(result, BattleEventType.Healed, PATIENT), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.ShieldApplied), Is.Empty);
        }

        [Test]
        public void TwoClericsShieldTheOverhealOfAMoveWithTheQuickeningRider()
        {
            BattleResult result = MenderHeals(1, hasQuickeningRider: true);
            BattleEvent heal = FirstHeal(result);

            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, PATIENT).Single(e => e.Tick == heal.Tick);

            Assert.That(shield.Amount, Is.EqualTo(HEAL - heal.Amount));
        }

        [Test]
        public void ThreeClericsAlsoHealTheNextMostHurtAllyWithTheOverheal()
        {
            BattleResult result = MenderHeals(2);
            BattleEvent heal = FirstHeal(result);

            BattleEvent second = EventsOf(result, BattleEventType.Healed, OTHER).First();

            Assert.That(second.Tick, Is.EqualTo(heal.Tick));
            Assert.That(second.Amount, Is.EqualTo(HEAL - heal.Amount));
            Assert.That(second.OtherUnitId, Is.EqualTo(MENDER));
            Assert.That(EventsOf(result, BattleEventType.Healed, PATIENT).Count(e => e.Tick == heal.Tick), Is.EqualTo(1), "never the healed ally again");
            Assert.That(EventsOf(result, BattleEventType.ShieldApplied, OTHER).Where(e => e.Tick == heal.Tick), Is.Empty, "the second heal overflows no further");
        }

        [Test]
        public void TwoClericsDoNotHealASecondAlly()
        {
            BattleResult result = MenderHeals(1);
            BattleEvent heal = FirstHeal(result);

            Assert.That(EventsOf(result, BattleEventType.Healed, OTHER).Where(e => e.Tick == heal.Tick), Is.Empty);
        }
    }
}
