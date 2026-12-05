using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Barbarian: a Barbarian's hits deal more per enemy next to it; (3) hits on it deal less per enemy next to it.</summary>
    public class BarbarianTests
    {
        private const int BRUTE = 0;
        private const int DAMAGE = 100;

        private static UnitDefinition Brute(int damage)
        {
            return ClassUnit("Brute", ClassIds.BARBARIAN, damage: damage, attackRange: 1);
        }

        /// <summary>The Brute (id 0) in front of three enemies (row 3, columns 2 to 4), or one enemy and one far away.</summary>
        private static BattleResult BruteHits(int fillers, bool isSurrounded = true)
        {
            TeamSetup teamB = isSurrounded
                ? TeamOf(Place(Idle("Left"), 2, 3), Place(Idle("Middle"), 3, 3), Place(Idle("Right"), 4, 3))
                : TeamOf(Place(Idle("Middle"), 3, 3), Place(Idle("Far"), 6, 5));
            return Fight(ClassTeam(ClassIds.BARBARIAN, fillers, Place(Brute(DAMAGE), 3, 2)), teamB);
        }

        private static int FirstHit(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Damaged).First(e => e.OtherUnitId == BRUTE).Amount;
        }

        [Test]
        public void TwoBarbariansHitHarderForEachEnemyNextToThem()
        {
            Assert.That(FirstHit(BruteHits(1)), Is.EqualTo(DAMAGE * (100 + 3 * TraitRules.BARBARIAN_PER_ENEMY_PERCENT) / 100));
        }

        [Test]
        public void TwoBarbariansCountOnlyTheEnemiesNextToThem()
        {
            Assert.That(FirstHit(BruteHits(1, isSurrounded: false)), Is.EqualTo(DAMAGE * (100 + TraitRules.BARBARIAN_PER_ENEMY_PERCENT) / 100));
        }

        [Test]
        public void OneBarbarianHitsForItsPlainDamage()
        {
            Assert.That(FirstHit(BruteHits(0)), Is.EqualTo(DAMAGE));
        }

        /// <summary>A hitter in the middle of three enemies next to the Brute hits it every second; team B's ids follow team A's.</summary>
        private static int FirstHitTaken(int fillers)
        {
            TeamSetup teamB = TeamOf(Place(ProtectionUnits.Hitter(DAMAGE), 3, 3), Place(Idle("Left"), 2, 3), Place(Idle("Right"), 4, 3));
            BattleResult result = Fight(ClassTeam(ClassIds.BARBARIAN, fillers, Place(Brute(1), 3, 2)), teamB);
            int hitter = 1 + fillers;
            return EventsOf(result, BattleEventType.Damaged, BRUTE).First(e => e.OtherUnitId == hitter).Amount;
        }

        [Test]
        public void ThreeBarbariansTakeLessForEachEnemyNextToThem()
        {
            Assert.That(FirstHitTaken(2), Is.EqualTo(DAMAGE * (100 - 3 * TraitRules.BARBARIAN_PER_ENEMY_PERCENT) / 100));
        }

        [Test]
        public void TwoBarbariansTakeFullDamage()
        {
            Assert.That(FirstHitTaken(1), Is.EqualTo(DAMAGE));
        }
    }
}
