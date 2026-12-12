using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Druid: a fallen Druid leaves a thornbush blocker on its cell; from level 11 the thornbush has Thorns. A unit grown in the fight has no class rule.</summary>
    public class DruidTests
    {
        private const int OAK = 0;
        private const int FOE = 1;
        private const int DRUID_HP = 100;
        private const int THORNBUSH_HP = DRUID_HP * TraitRules.DRUID_THORNBUSH_HP_PERCENT / 100;

        /// <summary>A 100 HP Druid (id 0) with an enemy (id 1) next to it that one-shots it at tick 10 (a level 11 Druid, with twice the HP, at tick 30) and hits again every second.</summary>
        private static BattleResult DruidFalls(int level = 1, int foeRange = 6)
        {
            return Fight(TeamOf(Place(ClassUnit("Oak", ClassIds.DRUID, maxHp: DRUID_HP), 3, 2, level)),
                TeamOf(Place(ProtectionUnits.Hitter(100, attackRange: foeRange), 3, 3)));
        }

        private static BattleEvent ThornbushOf(BattleResult result, int druid)
        {
            return EventsOf(result, BattleEventType.Summoned).Single(e => e.OtherUnitId == druid);
        }

        [Test]
        public void ADruidLeavesAThornbushWhereItFell()
        {
            BattleResult result = DruidFalls();

            BattleEvent grown = ThornbushOf(result, OAK);

            Assert.That(grown.Tick, Is.EqualTo(EventsOf(result, BattleEventType.Died, OAK).Single().Tick));
            Assert.That(grown.IsThornbush, Is.True);
            Assert.That(grown.To, Is.EqualTo(new Cell(3, 2)));
            Assert.That(grown.Amount, Is.EqualTo(THORNBUSH_HP));
            Assert.That(result.Units[grown.UnitId].Definition.Name, Is.EqualTo(DruidThornbush.NAME));
        }

        [Test]
        public void AnEnemyTeamDruidLeavesAThornbush()
        {
            TeamSetup teamA = TeamOf(Place(ProtectionUnits.Hitter(100, attackRange: 6), 3, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(ClassUnit("Oak", ClassIds.DRUID, maxHp: DRUID_HP), 3, 3)));

            BattleEvent grown = ThornbushOf(result, 1);

            Assert.That(grown.IsThornbush, Is.True);
            Assert.That(grown.To, Is.EqualTo(new Cell(3, 3)));
        }

        [Test]
        public void AUnitOfAnotherClassLeavesNothing()
        {
            BattleResult result = Fight(TeamOf(Place(ClassUnit("Oak", UnitDefinition.NO_CLASS, maxHp: DRUID_HP), 3, 2)),
                TeamOf(Place(ProtectionUnits.Hitter(100), 3, 3)));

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

            Assert.That(bushes, Has.Count.EqualTo(2), "each Druid leaves its own");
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
        public void ALevelElevenDruidsThornbushHasThorns()
        {
            BattleResult result = DruidFalls(UPGRADE_LEVEL, foeRange: 1);
            BattleEvent grown = ThornbushOf(result, OAK);

            BattleEvent thorns = EventsOf(result, BattleEventType.Damaged, FOE).First(e => e.IsThorns);

            Assert.That(thorns.OtherUnitId, Is.EqualTo(grown.UnitId));
            Assert.That(thorns.Amount, Is.EqualTo(SimulationRules.ScaleByRank(TraitRules.DRUID_THORNBUSH_THORNS, UPGRADE_LEVEL)));
        }

        [Test]
        public void ALevelTenDruidsThornbushHasNoThorns()
        {
            BattleResult result = DruidFalls(LEVEL_BELOW_UPGRADE, foeRange: 1);
            int bush = ThornbushOf(result, OAK).UnitId;

            Assert.That(EventsOf(result, BattleEventType.Damaged, bush), Is.Not.Empty, "the melee enemy hits it");
            Assert.That(EventsOf(result, BattleEventType.Damaged).Where(e => e.IsThorns), Is.Empty);
        }

        [Test]
        public void ATreantGrownInTheFightLeavesNoThornbush()
        {
            // A Druid Keeper grows a treant (a Druid in the data too) that the enemy kills; the treant leaves nothing. Only the Keeper's own
            // fall (in sudden death) may leave a thornbush.
            UnitDefinition treant = RosterUnits.Treant(maxHp: 50);
            var keeper = new UnitDefinition("Keeper", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: 10, classId: ClassIds.DRUID,
                ability: RosterUnits.SummonTreant(treant));
            BattleResult result = Fight(TeamOf(Place(keeper, 3, 0)), TeamOf(Place(ProtectionUnits.Hitter(100, attackRange: 6), 3, 5)));

            BattleEvent grown = EventsOf(result, BattleEventType.Summoned).First();

            Assert.That(grown.IsThornbush, Is.False);
            Assert.That(result.Units[grown.UnitId].Definition.ClassId, Is.EqualTo(ClassIds.DRUID));
            Assert.That(EventsOf(result, BattleEventType.Died, grown.UnitId), Is.Not.Empty, "the treant fell");
            Assert.That(EventsOf(result, BattleEventType.Summoned).Where(e => e.OtherUnitId == grown.UnitId), Is.Empty, "and left nothing");
            Assert.That(EventsOf(result, BattleEventType.Summoned).Where(e => e.IsThornbush).Select(e => e.OtherUnitId), Has.All.EqualTo(0), "only the Keeper's");
        }
    }
}
