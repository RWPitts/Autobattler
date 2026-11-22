using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>The first-target preview must name the same targets the engine really picks when a fight starts.</summary>
    public class FirstTargetsTests
    {
        [Test]
        public void ThePreviewNamesTheNearestEnemy()
        {
            TeamSetup teamA = TeamOf(Place(TestUnits.Shooter(), 3, 0));
            TeamSetup teamB = TeamOf(Place(TestUnits.Turret(), 3, 5), Place(TestUnits.Turret(), 5, 3));

            int[] targets = FirstTargets.Of(teamA, teamB);

            Assert.That(targets, Is.EqualTo(new[] { 2, 0, 0 }), "the enemy at distance 3 is nearer than the one at distance 5; both enemies pick the lone shooter");
            AssertMatchesTheFight(teamA, teamB);
        }

        [Test]
        public void ATieGoesToTheFrontMostRow()
        {
            TeamSetup teamA = TeamOf(Place(TestUnits.Shooter(), 3, 2));
            TeamSetup teamB = TeamOf(Place(TestUnits.Turret(), 6, 3), Place(TestUnits.Turret(), 3, 5));

            Assert.That(FirstTargets.Of(teamA, teamB)[0], Is.EqualTo(1), "both are 3 away; row 3 is closer to the midline than row 5");
            AssertMatchesTheFight(teamA, teamB);
        }

        [Test]
        public void ATieInTheSameRowGoesToTheLowestColumn()
        {
            TeamSetup teamA = TeamOf(Place(TestUnits.Shooter(), 3, 2));
            TeamSetup teamB = TeamOf(Place(TestUnits.Turret(), 4, 5), Place(TestUnits.Turret(), 2, 5));

            Assert.That(FirstTargets.Of(teamA, teamB)[0], Is.EqualTo(2));
            AssertMatchesTheFight(teamA, teamB);
        }

        [Test]
        public void ATieForTheEnemyTeamFollowsItsOwnFrontRow()
        {
            TeamSetup teamA = TeamOf(Place(TestUnits.Shooter(), 6, 2), Place(TestUnits.Shooter(), 0, 0));
            TeamSetup teamB = TeamOf(Place(TestUnits.Turret(), 3, 3));

            int[] targets = FirstTargets.Of(teamA, teamB);

            Assert.That(targets[2], Is.EqualTo(0), "from (3,3) the unit on (6,2) is 3 away and the one on (0,0) is 3 away too; the front-most row (2) wins");
            AssertMatchesTheFight(teamA, teamB);
        }

        [Test]
        public void DiagonalsCountAsOneStepOfDistance()
        {
            TeamSetup teamA = TeamOf(Place(TestUnits.Shooter(), 0, 0));
            TeamSetup teamB = TeamOf(Place(TestUnits.Turret(), 0, 4), Place(TestUnits.Turret(), 3, 3));

            Assert.That(FirstTargets.Of(teamA, teamB)[0], Is.EqualTo(2), "(3,3) is 3 away by Chebyshev distance, (0,4) is 4");
            AssertMatchesTheFight(teamA, teamB);
        }

        [Test]
        public void AUnitWithNoEnemiesHasNoTarget()
        {
            TeamSetup teamA = TeamOf(Place(TestUnits.Shooter(), 3, 0));

            Assert.That(FirstTargets.Of(teamA, TeamOf())[0], Is.EqualTo(FirstTargets.NONE));
        }

        [Test]
        public void TheAnswerHasOneEntryPerUnitInFightOrder()
        {
            TeamSetup teamA = TeamOf(Place(TestUnits.Shooter(), 0, 0), Place(TestUnits.Shooter(), 1, 0), Place(TestUnits.Shooter(), 2, 0));
            TeamSetup teamB = TeamOf(Place(TestUnits.Turret(), 4, 5), Place(TestUnits.Turret(), 5, 5));

            int[] targets = FirstTargets.Of(teamA, teamB);

            Assert.That(targets.Length, Is.EqualTo(5));
            Assert.That(targets.Take(3), Has.All.InRange(3, 4), "team A's units (ids 0 to 2) target team B's (ids 3 and 4)");
            Assert.That(targets.Skip(3), Has.All.InRange(0, 2));
        }

        [Test]
        public void TheCounterWheelNeverChangesATarget()
        {
            var counters = new CounterTable(new CounterRule(0, 1, 1200), new CounterRule(1, 0, 800));
            UnitDefinition attacker = TestUnits.Melee(attackDamage: 100, classId: 0, ability: null);
            TeamSetup teamA = TeamOf(Place(attacker, 3, 2));
            TeamSetup teamB = TeamOf(Place(TestUnits.Melee(classId: 1), 2, 3), Place(TestUnits.Melee(classId: 0), 4, 3));

            BattleResult result = BattleEngine.Simulate(1, teamA, teamB, counters);

            int firstTarget = EventsOf(result, BattleEventType.Attacked, 0)[0].OtherUnitId;
            Assert.That(FirstTargets.Of(teamA, teamB)[0], Is.EqualTo(firstTarget));
        }

        [Test]
        public void ARandomSetupAlwaysAgreesWithTheFight()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                var random = new SeededRandom(seed);
                TeamSetup teamA = RandomShooters(random, 0, 1 + random.NextInt(8));
                TeamSetup teamB = RandomShooters(random, SimulationRules.ROWS_PER_TEAM, 1 + random.NextInt(8));

                AssertMatchesTheFight(teamA, teamB, "seed " + seed);
            }
        }

        [Test]
        public void AMirroredSetupHasMirroredTargets()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var random = new SeededRandom(seed);
                TeamSetup teamA = RandomShooters(random, 0, 5);
                TeamSetup teamB = Mirror(teamA);

                int[] targets = FirstTargets.Of(teamA, teamB);

                for (int i = 0; i < teamA.Placements.Count; i++)
                {
                    int count = teamA.Placements.Count;
                    Assert.That(targets[i + count], Is.EqualTo(targets[i] - count), "unit " + i + ", seed " + seed + ": its mirror picks the mirrored target");
                }
            }
        }

        /// <summary>Builds shooters (range covers the board, huge HP) on distinct random cells of a half, so every unit attacks at once and nobody dies.</summary>
        private static TeamSetup RandomShooters(SeededRandom random, int firstRow, int unitCount)
        {
            var cells = new List<Cell>();
            for (int row = firstRow; row < firstRow + SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    cells.Add(new Cell(column, row));
                }
            }

            var placements = new List<UnitPlacement>();
            for (int i = 0; i < unitCount; i++)
            {
                int pick = random.NextInt(cells.Count);
                placements.Add(new UnitPlacement(TestUnits.Turret(), 1, cells[pick]));
                cells.RemoveAt(pick);
            }

            return new TeamSetup(placements);
        }

        /// <summary>Every unit's first Attacked event in a real fight names the target the preview gave it.</summary>
        private static void AssertMatchesTheFight(TeamSetup teamA, TeamSetup teamB, string message = "")
        {
            int[] preview = FirstTargets.Of(teamA, teamB);
            BattleResult result = Fight(teamA, teamB);

            for (int id = 0; id < preview.Length; id++)
            {
                List<BattleEvent> attacks = EventsOf(result, BattleEventType.Attacked, id);
                Assert.That(attacks, Is.Not.Empty, "unit " + id + " never attacked, so the setup does not test it. " + message);
                Assert.That(attacks[0].OtherUnitId, Is.EqualTo(preview[id]), "unit " + id + ". " + message);
            }
        }
    }
}
