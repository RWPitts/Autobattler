using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    public class MovementTests
    {
        [Test]
        public void UnitStepsOneCellEveryTenTicksUntilInRange()
        {
            var teamA = TeamOf(Place(TestUnits.Melee(), 3, 2));
            var teamB = TeamOf(Place(TestUnits.Turret(), 3, 5));

            BattleResult result = Fight(teamA, teamB);

            var moves = EventsOf(result, BattleEventType.Moved, 0);
            Assert.That(moves.Select(e => e.Tick), Is.EqualTo(new[] { 0, 10 }));
            Assert.That(moves.Select(e => e.To), Is.EqualTo(new[] { new Cell(2, 3), new Cell(2, 4) }));
            Assert.That(EventsOf(result, BattleEventType.Attacked, 0).First().Tick, Is.EqualTo(11), "in range one tick after the last step");
        }

        [Test]
        public void MoveIntervalIsPerUnit()
        {
            var slow = TestUnits.Melee(moveInterval: 25);
            var teamA = TeamOf(Place(slow, 3, 2));
            var teamB = TeamOf(Place(TestUnits.Turret(), 3, 5));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(EventsOf(result, BattleEventType.Moved, 0).Select(e => e.Tick), Is.EqualTo(new[] { 0, 25 }));
        }

        [Test]
        public void UnitWalksAroundAWallOfAllies()
        {
            // The turrets in row 1 block columns 2-4, so the walker needs five steps instead of four.
            var walker = TestUnits.Melee();
            var teamA = TeamOf(
                Place(walker, 3, 0),
                Place(TestUnits.Turret(), 2, 1), Place(TestUnits.Turret(), 3, 1), Place(TestUnits.Turret(), 4, 1));
            var teamB = TeamOf(Place(TestUnits.Turret(), 3, 5));

            BattleResult result = Fight(teamA, teamB);

            var moves = EventsOf(result, BattleEventType.Moved, 0);
            Assert.That(moves.Count, Is.EqualTo(5));
            Assert.That(moves.Select(e => e.Tick), Is.EqualTo(new[] { 0, 10, 20, 30, 40 }));
            Assert.That(moves.Any(e => e.To.Row == 1 && e.To.Column >= 2 && e.To.Column <= 4), Is.False, "the wall cells are occupied");
            Cell last = moves.Last().To;
            Assert.That(System.Math.Max(System.Math.Abs(last.Column - 3), System.Math.Abs(last.Row - 5)), Is.EqualTo(1));
        }

        [Test]
        public void UnitsContestingACellBothStayPutThenReplanAroundIt()
        {
            // Both walkers want (2,4) on tick 10. Neither moves; on tick 11 both treat (2,4) as blocked.
            var teamA = TeamOf(Place(TestUnits.Melee(), 2, 2), Place(TestUnits.Melee(), 4, 2));
            var teamB = TeamOf(Place(TestUnits.Turret(), 3, 5));

            BattleResult result = Fight(teamA, teamB);

            var contested = new Cell(2, 4);
            foreach (int unitId in new[] { 0, 1 })
            {
                var moves = EventsOf(result, BattleEventType.Moved, unitId);
                Assert.That(moves.Any(e => e.Tick == 10), Is.False, "unit " + unitId + " must not move on the contested tick");
                BattleEvent retry = moves.First(e => e.Tick > 10);
                Assert.That(retry.Tick, Is.EqualTo(11), "the failed step did not use up the move cooldown");
                Assert.That(retry.To, Is.Not.EqualTo(contested));
            }
        }

        [Test]
        public void NoTwoUnitsEverShareACellInBigFights()
        {
            var random = new SeededRandom(2024);
            for (int fight = 0; fight < 30; fight++)
            {
                TeamSetup teamA = RandomTeam(random, 0, 6);
                TeamSetup teamB = RandomTeam(random, SimulationRules.ROWS_PER_TEAM, 6);

                BattleResult result = Fight(teamA, teamB, fight);

                AssertNoSharedCells(teamA, teamB, result);
            }
        }

        private static void AssertNoSharedCells(TeamSetup teamA, TeamSetup teamB, BattleResult result)
        {
            var cells = new List<Cell>();
            cells.AddRange(teamA.Placements.Select(p => p.Cell));
            cells.AddRange(teamB.Placements.Select(p => p.Cell));
            var alive = Enumerable.Repeat(true, cells.Count).ToList();

            var occupiedAtTickStart = new HashSet<Cell>(cells);
            var claimedThisTick = new HashSet<Cell>();
            int tick = 0;

            foreach (BattleEvent e in result.Events)
            {
                if (e.Tick != tick)
                {
                    tick = e.Tick;
                    occupiedAtTickStart = new HashSet<Cell>(cells.Where((c, i) => alive[i]));
                    claimedThisTick.Clear();
                }

                if (e.Type == BattleEventType.Died)
                {
                    alive[e.UnitId] = false;
                }
                else if (e.Type == BattleEventType.Summoned)
                {
                    Assert.That(e.UnitId, Is.EqualTo(cells.Count), "a grown unit takes the next id");
                    Assert.That(cells.Where((c, i) => alive[i]).Contains(e.To), Is.False, "tick " + e.Tick + ": a treant grew on the occupied " + e.To);
                    cells.Add(e.To);
                    alive.Add(true);
                }
                else if (e.Type == BattleEventType.Moved)
                {
                    Assert.That(e.From, Is.EqualTo(cells[e.UnitId]), "a move starts where the unit stands");
                    Assert.That(occupiedAtTickStart.Contains(e.To), Is.False, "tick " + e.Tick + ": " + e.To + " was occupied");
                    Assert.That(claimedThisTick.Add(e.To), Is.True, "tick " + e.Tick + ": two units moved to " + e.To);
                    cells[e.UnitId] = e.To;
                }
            }

            for (int i = 0; i < cells.Count; i++)
            {
                Assert.That(result.Units[i].Cell, Is.EqualTo(cells[i]));
            }
        }
    }
}
