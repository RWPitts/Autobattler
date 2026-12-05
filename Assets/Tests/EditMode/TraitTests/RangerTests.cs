using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Ranger: a Ranger's hits deal more the farther the target; (3) Rangers reach one cell farther.</summary>
    public class RangerTests
    {
        private const int HAWK = 0;
        private const int DAMAGE = 100;

        /// <summary>A Ranger (id 0) in team A's back row shoots an enemy 5 cells away; the enemy is the last unit.</summary>
        private static BattleResult ShootsFromFar(int fillers)
        {
            return Fight(ClassTeam(ClassIds.RANGER, fillers, Place(ClassUnit("Hawk", ClassIds.RANGER, damage: DAMAGE), 3, 0)), TeamOf(Place(Idle("Foe"), 3, 5)));
        }

        private static BattleEvent FirstHit(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Damaged).First(e => e.OtherUnitId == HAWK);
        }

        [Test]
        public void TwoRangersHitHarderTheFartherTheTarget()
        {
            BattleEvent hit = FirstHit(ShootsFromFar(1));

            Assert.That(hit.Amount, Is.EqualTo(DAMAGE * (100 + 4 * TraitRules.RANGER_DAMAGE_PER_CELL_PERCENT) / 100), "4 cells beyond the first");
        }

        [Test]
        public void OneRangerHitsForItsPlainDamage()
        {
            Assert.That(FirstHit(ShootsFromFar(0)).Amount, Is.EqualTo(DAMAGE));
        }

        [Test]
        public void TwoRangersGetNoBonusNextToTheTarget()
        {
            BattleResult result = Fight(ClassTeam(ClassIds.RANGER, 1, Place(ClassUnit("Hawk", ClassIds.RANGER, damage: DAMAGE), 3, 2)),
                TeamOf(Place(Idle("Foe"), 3, 3)));

            Assert.That(FirstHit(result).Amount, Is.EqualTo(DAMAGE));
        }

        /// <summary>A range 2 Ranger (id 0) 3 cells from an enemy that never moves.</summary>
        private static BattleResult ThreeCellsAway(int fillers)
        {
            return Fight(ClassTeam(ClassIds.RANGER, fillers, Place(ClassUnit("Hawk", ClassIds.RANGER, attackRange: 2), 3, 1)), TeamOf(Place(Idle("Foe"), 3, 4)));
        }

        [Test]
        public void ThreeRangersShootFromACellTheirRangeCouldNotReach()
        {
            BattleResult result = ThreeCellsAway(2);

            Assert.That(EventsOf(result, BattleEventType.Moved, HAWK), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Attacked, HAWK).First().Tick, Is.EqualTo(10));
        }

        [Test]
        public void TwoRangersStepCloserFirst()
        {
            BattleResult result = ThreeCellsAway(1);

            Assert.That(EventsOf(result, BattleEventType.Moved, HAWK).First().Tick,
                Is.LessThan(EventsOf(result, BattleEventType.Attacked, HAWK).First().Tick));
        }
    }
}
