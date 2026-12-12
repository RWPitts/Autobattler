using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Barbarian: a Barbarian's hits deal more per enemy next to it; from level 11 hits on it deal less per enemy next to it.</summary>
    public class BarbarianTests
    {
        private const int BRUTE = 0;
        private const int DAMAGE = 100;

        private static UnitDefinition Brute(int damage, int classId = ClassIds.BARBARIAN)
        {
            return ClassUnit("Brute", classId, damage: damage, attackRange: 1);
        }

        /// <summary>The Brute (id 0) in front of three enemies (row 3, columns 2 to 4), or one enemy and one far away.</summary>
        private static BattleResult BruteHits(bool isSurrounded = true, int classId = ClassIds.BARBARIAN)
        {
            TeamSetup teamB = isSurrounded
                ? TeamOf(Place(Idle("Left"), 2, 3), Place(Idle("Middle"), 3, 3), Place(Idle("Right"), 4, 3))
                : TeamOf(Place(Idle("Middle"), 3, 3), Place(Idle("Far"), 6, 5));
            return Fight(TeamOf(Place(Brute(DAMAGE, classId), 3, 2)), teamB);
        }

        private static int FirstHit(BattleResult result, int brute = BRUTE)
        {
            return EventsOf(result, BattleEventType.Damaged).First(e => e.OtherUnitId == brute).Amount;
        }

        [Test]
        public void ABarbarianHitsHarderForEachEnemyNextToIt()
        {
            Assert.That(FirstHit(BruteHits()), Is.EqualTo(DAMAGE * (100 + 3 * TraitRules.BARBARIAN_PER_ENEMY_PERCENT) / 100));
        }

        [Test]
        public void ABarbarianCountsOnlyTheEnemiesNextToIt()
        {
            Assert.That(FirstHit(BruteHits(isSurrounded: false)), Is.EqualTo(DAMAGE * (100 + TraitRules.BARBARIAN_PER_ENEMY_PERCENT) / 100));
        }

        [Test]
        public void AUnitOfAnotherClassHitsForItsPlainDamage()
        {
            Assert.That(FirstHit(BruteHits(classId: UnitDefinition.NO_CLASS)), Is.EqualTo(DAMAGE));
        }

        [Test]
        public void AnEnemyTeamBarbarianHitsHarderForEachEnemyNextToIt()
        {
            TeamSetup teamA = TeamOf(Place(Idle("Left"), 2, 2), Place(Idle("Middle"), 3, 2), Place(Idle("Right"), 4, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(Brute(DAMAGE), 3, 3)));

            Assert.That(FirstHit(result, 3), Is.EqualTo(DAMAGE * (100 + 3 * TraitRules.BARBARIAN_PER_ENEMY_PERCENT) / 100));
        }

        /// <summary>A hitter (id 1) in the middle of three enemies next to the Brute (id 0) hits it every second.</summary>
        private static int FirstHitTaken(int level)
        {
            TeamSetup teamB = TeamOf(Place(ProtectionUnits.Hitter(DAMAGE), 3, 3), Place(Idle("Left"), 2, 3), Place(Idle("Right"), 4, 3));
            BattleResult result = Fight(TeamOf(Place(Brute(1), 3, 2, level)), teamB);
            return EventsOf(result, BattleEventType.Damaged, BRUTE).First(e => e.OtherUnitId == 1).Amount;
        }

        [Test]
        public void ALevelElevenBarbarianTakesLessForEachEnemyNextToIt()
        {
            Assert.That(FirstHitTaken(UPGRADE_LEVEL), Is.EqualTo(DAMAGE * (100 - 3 * TraitRules.BARBARIAN_PER_ENEMY_PERCENT) / 100));
        }

        [Test]
        public void ALevelTenBarbarianTakesFullDamage()
        {
            Assert.That(FirstHitTaken(LEVEL_BELOW_UPGRADE), Is.EqualTo(DAMAGE));
        }
    }
}
