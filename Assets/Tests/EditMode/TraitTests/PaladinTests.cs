using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Paladin: Paladins start the fight with a shield; (3) the ally directly behind each Paladin does too.</summary>
    public class PaladinTests
    {
        private const int SHIELD = TestUnits.BIG_HP * TraitRules.PALADIN_SHIELD_PERCENT / 100;
        private const int SQUIRE_HP = 1000;
        private const int SQUIRE_SHIELD = SQUIRE_HP * TraitRules.PALADIN_SHIELD_PERCENT / 100;

        private static UnitDefinition Paladin(string name)
        {
            return ClassUnit(name, ClassIds.PALADIN);
        }

        private static UnitDefinition Squire(string name)
        {
            return ClassUnit(name, UnitDefinition.NO_CLASS, maxHp: SQUIRE_HP);
        }

        private static BattleResult FightWith(TeamSetup teamA)
        {
            return Fight(teamA, TeamOf(Place(Idle("Foe"), 3, 5)));
        }

        [Test]
        public void TwoPaladinsStartTheFightWithAShield()
        {
            BattleResult result = FightWith(ClassTeam(ClassIds.PALADIN, 1, Place(Paladin("Knight"), 3, 1)));

            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, 0).First();

            Assert.That(shield.Tick, Is.EqualTo(0));
            Assert.That(shield.Amount, Is.EqualTo(SHIELD));
            Assert.That(shield.OtherUnitId, Is.EqualTo(0));
        }

        [Test]
        public void OnePaladinStartsWithoutAShield()
        {
            BattleResult result = FightWith(TeamOf(Place(Paladin("Knight"), 3, 1)));

            Assert.That(EventsOf(result, BattleEventType.ShieldApplied), Is.Empty);
        }

        /// <summary>A Paladin (id 0) with a squire behind it (id 1) and a page diagonally behind it (id 2).</summary>
        private static BattleResult SquireBehind(int fillers)
        {
            return FightWith(ClassTeam(ClassIds.PALADIN, fillers, Place(Paladin("Knight"), 3, 1), Place(Squire("Squire"), 3, 0), Place(Squire("Page"), 4, 0)));
        }

        [Test]
        public void ThreePaladinsAlsoShieldTheAllyDirectlyBehindEach()
        {
            BattleResult result = SquireBehind(2);

            BattleEvent shield = EventsOf(result, BattleEventType.ShieldApplied, 1).Single();

            Assert.That(shield.Tick, Is.EqualTo(0));
            Assert.That(shield.Amount, Is.EqualTo(SQUIRE_SHIELD), "a share of the squire's own max HP");
            Assert.That(shield.OtherUnitId, Is.EqualTo(0));
            Assert.That(EventsOf(result, BattleEventType.ShieldApplied, 2), Is.Empty, "diagonally behind is not behind");
        }

        [Test]
        public void TwoPaladinsDoNotShieldTheAllyBehind()
        {
            BattleResult result = SquireBehind(1);

            Assert.That(EventsOf(result, BattleEventType.ShieldApplied, 0), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.ShieldApplied, 1), Is.Empty);
        }

        [Test]
        public void ATeamBPaladinShieldsTheAllyOneRowNearerItsOwnBackEdge()
        {
            TeamSetup teamB = TeamOf(Place(Paladin("Knight"), 3, 4), Place(Squire("Squire"), 3, 5), Place(Squire("Scout"), 3, 3),
                Place(Paladin("Guard"), 0, 3), Place(Paladin("Warden"), 1, 3));

            BattleResult result = Fight(TeamOf(Place(Idle("Foe"), 3, 0)), teamB);

            Assert.That(EventsOf(result, BattleEventType.ShieldApplied, 2).Single().OtherUnitId, Is.EqualTo(1));
            Assert.That(EventsOf(result, BattleEventType.ShieldApplied, 3), Is.Empty, "in front of it, not behind");
        }
    }
}
