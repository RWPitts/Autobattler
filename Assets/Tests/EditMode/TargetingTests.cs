using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    public class TargetingTests
    {
        private static int FirstTargetOf(BattleResult result, int attackerId)
        {
            return EventsOf(result, BattleEventType.Attacked, attackerId)[0].OtherUnitId;
        }

        [Test]
        public void AttackerPicksTheNearestEnemy()
        {
            var shooter = TestUnits.Shooter();
            var teamA = TeamOf(Place(shooter, 3, 0));
            var teamB = TeamOf(Place(TestUnits.Turret(), 3, 5), Place(TestUnits.Turret(), 5, 3));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(FirstTargetOf(result, 0), Is.EqualTo(2), "the enemy at distance 3 beats the one at distance 5");
        }

        [Test]
        public void DiagonalsCountAsOneStepOfDistance()
        {
            var shooter = TestUnits.Shooter();
            var teamA = TeamOf(Place(shooter, 0, 0));
            var teamB = TeamOf(Place(TestUnits.Turret(), 0, 4), Place(TestUnits.Turret(), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(FirstTargetOf(result, 0), Is.EqualTo(2), "(3,3) is 3 away by Chebyshev distance, (0,4) is 4");
        }

        [Test]
        public void TiesGoToTheFrontMostRow()
        {
            var teamA = TeamOf(Place(TestUnits.Shooter(), 3, 2));
            var teamB = TeamOf(Place(TestUnits.Turret(), 6, 3), Place(TestUnits.Turret(), 3, 5));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(FirstTargetOf(result, 0), Is.EqualTo(1), "both are 3 away; row 3 is closer to the midline than row 5");
        }

        [Test]
        public void TiesInTheSameRowGoToTheLowestColumn()
        {
            var teamA = TeamOf(Place(TestUnits.Shooter(), 3, 2));
            var teamB = TeamOf(Place(TestUnits.Turret(), 4, 5), Place(TestUnits.Turret(), 2, 5));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(FirstTargetOf(result, 0), Is.EqualTo(2));
        }

        [Test]
        public void TeamBBreaksTiesTowardItsOwnFrontRowToo()
        {
            var teamA = TeamOf(Place(TestUnits.Turret(), 6, 2), Place(TestUnits.Turret(), 3, 0));
            var teamB = TeamOf(Place(TestUnits.Shooter(), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(FirstTargetOf(result, 2), Is.EqualTo(0), "row 2 is the row closest to the midline for team A's units");
        }

        [Test]
        public void AttackerKeepsItsTargetEvenWhenAnEnemyGetsCloser()
        {
            var shooter = TestUnits.Shooter(attackDamage: 100);
            var teamA = TeamOf(Place(shooter, 3, 0));
            var teamB = TeamOf(Place(TestUnits.Turret(maxHp: 1000), 3, 3), Place(TestUnits.Melee(), 6, 5));

            BattleResult result = Fight(teamA, teamB);

            int firstTargetDeathTick = EventsOf(result, BattleEventType.Died, 1).Single().Tick;
            Cell walkerCell = EventsOf(result, BattleEventType.Moved, 2).Last().To;
            Assert.That(ChebyshevDistance(walkerCell, new Cell(3, 0)), Is.EqualTo(1), "the walker ends up adjacent, nearer than the turret");

            var shots = EventsOf(result, BattleEventType.Attacked, 0);
            Assert.That(shots.Where(e => e.Tick <= firstTargetDeathTick).All(e => e.OtherUnitId == 1), Is.True);
            Assert.That(shots.Where(e => e.Tick > firstTargetDeathTick).All(e => e.OtherUnitId == 2), Is.True);
            Assert.That(shots.Any(e => e.Tick > firstTargetDeathTick), Is.True);
        }

        private static int ChebyshevDistance(Cell a, Cell b)
        {
            return System.Math.Max(System.Math.Abs(a.Column - b.Column), System.Math.Abs(a.Row - b.Row));
        }
    }
}
