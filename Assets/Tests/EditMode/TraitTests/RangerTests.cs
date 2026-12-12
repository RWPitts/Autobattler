using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Ranger: a Ranger's hits deal more the farther the target; from level 11 it reaches one cell farther.</summary>
    public class RangerTests
    {
        private const int HAWK = 0;
        private const int DAMAGE = 100;

        private static UnitDefinition Hawk(int classId = ClassIds.RANGER)
        {
            return ClassUnit("Hawk", classId, damage: DAMAGE);
        }

        private static BattleEvent FirstHit(BattleResult result, int hawk = HAWK)
        {
            return EventsOf(result, BattleEventType.Damaged).First(e => e.OtherUnitId == hawk);
        }

        private static int BonusFor(int cellsBeyondOne)
        {
            return DAMAGE * (100 + cellsBeyondOne * TraitRules.RANGER_DAMAGE_PER_CELL_PERCENT) / 100;
        }

        /// <summary>A Ranger (id 0) in team A's back row shoots an enemy 5 cells away.</summary>
        private static BattleResult ShootsFromFar(int classId = ClassIds.RANGER)
        {
            return Fight(TeamOf(Place(Hawk(classId), 3, 0)), TeamOf(Place(Idle("Foe"), 3, 5)));
        }

        [Test]
        public void ARangerHitsHarderTheFartherTheTarget()
        {
            Assert.That(FirstHit(ShootsFromFar()).Amount, Is.EqualTo(BonusFor(4)), "4 cells beyond the first");
        }

        [Test]
        public void AnEnemyTeamRangerHitsHarderTheFartherTheTarget()
        {
            BattleResult result = Fight(TeamOf(Place(Idle("Foe"), 3, 0)), TeamOf(Place(Hawk(), 3, 5)));

            Assert.That(FirstHit(result, 1).Amount, Is.EqualTo(BonusFor(4)));
        }

        [Test]
        public void TwoRangersEachGetTheBonus()
        {
            BattleResult result = Fight(TeamOf(Place(Hawk(), 3, 0), Place(Hawk(), 4, 0)), TeamOf(Place(Idle("Foe"), 3, 5)));

            Assert.That(FirstHit(result, 0).Amount, Is.EqualTo(BonusFor(4)));
            Assert.That(FirstHit(result, 1).Amount, Is.EqualTo(BonusFor(4)));
        }

        [Test]
        public void AUnitOfAnotherClassHitsForItsPlainDamage()
        {
            Assert.That(FirstHit(ShootsFromFar(UnitDefinition.NO_CLASS)).Amount, Is.EqualTo(DAMAGE));
        }

        [Test]
        public void ARangerGetsNoBonusNextToTheTarget()
        {
            BattleResult result = Fight(TeamOf(Place(Hawk(), 3, 2)), TeamOf(Place(Idle("Foe"), 3, 3)));

            Assert.That(FirstHit(result).Amount, Is.EqualTo(DAMAGE));
        }

        /// <summary>A range 2 Ranger (id 0) 3 cells from an enemy that never moves.</summary>
        private static BattleResult ThreeCellsAway(int level)
        {
            return Fight(TeamOf(Place(ClassUnit("Hawk", ClassIds.RANGER, attackRange: 2), 3, 1, level)), TeamOf(Place(Idle("Foe"), 3, 4)));
        }

        [Test]
        public void ALevelElevenRangerShootsFromACellItsRangeCouldNotReach()
        {
            BattleResult result = ThreeCellsAway(UPGRADE_LEVEL);

            Assert.That(EventsOf(result, BattleEventType.Moved, HAWK), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Attacked, HAWK).First().Tick, Is.EqualTo(10));
        }

        [Test]
        public void ALevelTenRangerStepsCloserFirst()
        {
            BattleResult result = ThreeCellsAway(LEVEL_BELOW_UPGRADE);

            Assert.That(EventsOf(result, BattleEventType.Moved, HAWK).First().Tick,
                Is.LessThan(EventsOf(result, BattleEventType.Attacked, HAWK).First().Tick));
        }
    }
}
