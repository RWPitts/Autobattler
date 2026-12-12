using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Cleric: a Cleric's move overheal becomes a shield on the healed ally; from level 11 it also heals the next most-hurt ally.</summary>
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
        /// The Mender (id 0) heals the patient (50 of 100 HP, in front, so it wins the tie with the other ally) for its move's healing, which
        /// is mostly overheal. The other ally is at 500 of 1000 HP.
        /// </summary>
        private static TeamSetup MenderTeam(int level, bool hasQuickeningRider = false)
        {
            return TeamOf(Place(Mender(hasQuickeningRider), 3, 1, level),
                Place(ClassUnit("Patient", UnitDefinition.NO_CLASS, maxHp: 100), 4, 2).StartingAtHalfHp(),
                Place(ClassUnit("Other", UnitDefinition.NO_CLASS, maxHp: 1000), 5, 0).StartingAtHalfHp());
        }

        private static BattleResult MenderHeals(int level = 1, bool hasQuickeningRider = false)
        {
            return Fight(MenderTeam(level, hasQuickeningRider), TeamOf(Place(Idle("Foe"), 3, 5)));
        }

        private static BattleEvent FirstHeal(BattleResult result, int patient = PATIENT)
        {
            return EventsOf(result, BattleEventType.Healed, patient).First();
        }

        [Test]
        public void AClericTurnsTheMovesOverhealIntoAShield()
        {
            BattleResult result = MenderHeals();
            BattleEvent heal = FirstHeal(result);

            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, PATIENT).First();

            Assert.That(heal.OtherUnitId, Is.EqualTo(MENDER));
            Assert.That(shield.Tick, Is.EqualTo(heal.Tick));
            Assert.That(shield.Amount, Is.EqualTo(HEAL - heal.Amount));
            Assert.That(shield.OtherUnitId, Is.EqualTo(MENDER));
        }

        [Test]
        public void AnEnemyTeamClericTurnsTheMovesOverhealIntoAShield()
        {
            BattleResult result = Fight(TeamOf(Place(Idle("Foe"), 3, 0)), Mirror(MenderTeam(1)));
            int mender = 1;
            int patient = 2;

            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, patient).First();

            Assert.That(shield.Amount, Is.EqualTo(HEAL - FirstHeal(result, patient).Amount));
            Assert.That(shield.OtherUnitId, Is.EqualTo(mender));
        }

        [Test]
        public void ANonClericsHealOverflowsAndIsLost()
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(HEAL));
            UnitDefinition healer = ClassUnit("Healer", UnitDefinition.NO_CLASS, ability: mend, maxMana: 10);
            TeamSetup teamA = TeamOf(Place(healer, 3, 1), Place(ClassUnit("Patient", UnitDefinition.NO_CLASS, maxHp: 100), 4, 2).StartingAtHalfHp());

            BattleResult result = Fight(teamA, TeamOf(Place(Idle("Foe"), 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.Healed, PATIENT), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.ShieldApplied), Is.Empty);
        }

        [Test]
        public void AClericShieldsTheOverhealOfAMoveWithTheQuickeningRider()
        {
            BattleResult result = MenderHeals(hasQuickeningRider: true);
            BattleEvent heal = FirstHeal(result);

            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, PATIENT).Single(e => e.Tick == heal.Tick);

            Assert.That(shield.Amount, Is.EqualTo(HEAL - heal.Amount));
        }

        [Test]
        public void ALevelElevenClericAlsoHealsTheNextMostHurtAllyWithTheOverheal()
        {
            BattleResult result = MenderHeals(UPGRADE_LEVEL);
            BattleEvent heal = FirstHeal(result);
            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, PATIENT).First(e => e.Tick == heal.Tick);

            BattleEvent second = EventsOf(result, BattleEventType.Healed, OTHER).First();

            Assert.That(second.Tick, Is.EqualTo(heal.Tick));
            Assert.That(second.Amount, Is.EqualTo(shield.Amount), "the overheal");
            Assert.That(second.OtherUnitId, Is.EqualTo(MENDER));
            Assert.That(EventsOf(result, BattleEventType.Healed, PATIENT).Count(e => e.Tick == heal.Tick), Is.EqualTo(1), "never the healed ally again");
            Assert.That(EventsOf(result, BattleEventType.ShieldApplied, OTHER).Where(e => e.Tick == heal.Tick), Is.Empty, "the second heal overflows no further");
        }

        [Test]
        public void ALevelTenClericDoesNotHealASecondAlly()
        {
            BattleResult result = MenderHeals(LEVEL_BELOW_UPGRADE);
            BattleEvent heal = FirstHeal(result);

            Assert.That(EventsOf(result, BattleEventType.ShieldApplied, PATIENT), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.Healed, OTHER).Where(e => e.Tick == heal.Tick), Is.Empty);
        }
    }
}
