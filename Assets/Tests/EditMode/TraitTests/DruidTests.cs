using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Druid: a fallen Druid leaves a thornbush blocker on its cell; (3) the thornbush has Thorns.</summary>
    public class DruidTests
    {
        private const int OAK = 0;
        private const int DRUID_HP = 100;
        private const int THORNBUSH_HP = DRUID_HP * TraitRules.DRUID_THORNBUSH_HP_PERCENT / 100;

        /// <summary>A 100 HP Druid (id 0) with an enemy next to it that one-shots it at tick 10 and hits again every second.</summary>
        private static BattleResult DruidFalls(int fillers, int foeRange = 6)
        {
            return Fight(ClassTeam(ClassIds.DRUID, fillers, Place(ClassUnit("Oak", ClassIds.DRUID, maxHp: DRUID_HP), 3, 2)),
                TeamOf(Place(ProtectionUnits.Hitter(100, attackRange: foeRange), 3, 3)));
        }

        private static BattleEvent ThornbushOf(BattleResult result, int druid)
        {
            return EventsOf(result, BattleEventType.Summoned).Single(e => e.OtherUnitId == druid);
        }

        [Test]
        public void TwoDruidsLeaveAThornbushWhereADruidFell()
        {
            BattleResult result = DruidFalls(1);

            BattleEvent grown = ThornbushOf(result, OAK);

            Assert.That(grown.Tick, Is.EqualTo(EventsOf(result, BattleEventType.Died, OAK).Single().Tick));
            Assert.That(grown.IsThornbush, Is.True);
            Assert.That(grown.To, Is.EqualTo(new Cell(3, 2)));
            Assert.That(grown.Amount, Is.EqualTo(THORNBUSH_HP));
            Assert.That(result.Units[grown.UnitId].Definition.Name, Is.EqualTo(DruidThornbush.NAME));
        }

        [Test]
        public void OneDruidLeavesNothing()
        {
            BattleResult result = DruidFalls(0);

            Assert.That(EventsOf(result, BattleEventType.Died, OAK), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.Summoned), Is.Empty);
        }

        [Test]
        public void AThornbushNeverActsButIsHitAndKeepsItsTeamInTheFight()
        {
            // Two 1000 HP Druids are the whole team; each leaves a 400 HP thornbush the enemy has to cut down too.
            TeamSetup teamA = TeamOf(Place(ClassUnit("Oak", ClassIds.DRUID, maxHp: 1000), 3, 2), Place(ClassUnit("Elm", ClassIds.DRUID, maxHp: 1000), 4, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(ProtectionUnits.Hitter(100), 3, 3)));

            var bushes = EventsOf(result, BattleEventType.Summoned).Select(e => e.UnitId).ToList();

            Assert.That(bushes, Has.Count.EqualTo(2));
            foreach (int bush in bushes)
            {
                Assert.That(result.Events.Where(e => e.UnitId == bush && (e.Type == BattleEventType.Attacked || e.Type == BattleEventType.Moved
                    || e.Type == BattleEventType.Cast || e.Type == BattleEventType.ManaChanged)), Is.Empty, "a blocker never acts");
                Assert.That(EventsOf(result, BattleEventType.Damaged, bush), Is.Not.Empty);
                Assert.That(EventsOf(result, BattleEventType.Died, bush), Is.Not.Empty);
            }

            Assert.That(EventsOf(result, BattleEventType.Died).Last().UnitId, Is.EqualTo(bushes.Last()), "the fight goes on until the last thornbush falls");
            Assert.That(result.Winner, Is.EqualTo(BattleWinner.TeamB));
        }

        [Test]
        public void ThreeDruidsGrowAThornbushWithThorns()
        {
            BattleResult result = DruidFalls(2, foeRange: 1);
            int bush = ThornbushOf(result, OAK).UnitId;

            BattleEvent thorns = EventsOf(result, BattleEventType.Damaged, 3).First(e => e.IsThorns);

            Assert.That(thorns.OtherUnitId, Is.EqualTo(bush));
            Assert.That(thorns.Amount, Is.EqualTo(TraitRules.DRUID_THORNBUSH_THORNS));
        }

        [Test]
        public void TwoDruidsGrowAThornbushWithoutThorns()
        {
            BattleResult result = DruidFalls(1, foeRange: 1);
            int bush = ThornbushOf(result, OAK).UnitId;

            Assert.That(EventsOf(result, BattleEventType.Damaged, bush), Is.Not.Empty, "the melee enemy hits it");
            Assert.That(EventsOf(result, BattleEventType.Damaged).Where(e => e.IsThorns), Is.Empty);
        }
    }
}
