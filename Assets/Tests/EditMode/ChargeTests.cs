using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.RosterUnits;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// A Raider's Flank: at the start of the fight it charges down the nearer edge lane at three times its walking pace, to the cell before the first
    /// enemy in that lane (or the enemy's back row when the lane is empty), then fights as normal. Ties pick the edge with fewer enemies, then column 0.
    /// </summary>
    public class ChargeTests
    {
        private const int RAIDER = 0;

        private static List<BattleEvent> ChargeSteps(BattleResult result, int unitId = RAIDER)
        {
            return EventsOf(result, BattleEventType.Moved, unitId).Where(e => e.Amount > 0).ToList();
        }

        private static BattleEvent Only(BattleResult result, BattleEventType type, int unitId = RAIDER)
        {
            List<BattleEvent> events = EventsOf(result, type, unitId);
            Assert.That(events.Count, Is.EqualTo(1), type + " of unit " + unitId);
            return events[0];
        }

        private static BattleResult Charge(UnitPlacement raider, params UnitPlacement[] enemies)
        {
            return Fight(TeamOf(raider), TeamOf(enemies));
        }

        [Test]
        public void ARaiderChargesDownTheNearerEdgeLaneToTheEnemyBackRowWhenTheLaneIsEmpty()
        {
            BattleResult result = Charge(Place(Raider(), 1, 1), Place(Statue(), 3, 4));

            BattleEvent started = Only(result, BattleEventType.ChargeStarted);
            List<BattleEvent> steps = ChargeSteps(result);

            Assert.That(started.From, Is.EqualTo(new Cell(1, 1)));
            Assert.That(started.To, Is.EqualTo(new Cell(0, 5)), "column 0 is nearer, and its lane is empty, so the enemy back row");
            Assert.That(steps.Select(e => e.To), Is.EqualTo(new[] { new Cell(0, 1), new Cell(0, 2), new Cell(0, 3), new Cell(0, 4), new Cell(0, 5) }));
            Assert.That(Only(result, BattleEventType.ChargeEnded).To, Is.EqualTo(new Cell(0, 5)));
        }

        [Test]
        public void TheChargeStepsRunAtThreeTimesTheWalkingPace()
        {
            BattleResult result = Charge(Place(Raider(), 1, 1), Place(Statue(), 3, 4));

            List<BattleEvent> steps = ChargeSteps(result);

            Assert.That(CHARGE_STEP_TICKS * SimulationRules.FLANK_SPEED_FACTOR, Is.EqualTo(RAIDER_MOVE_INTERVAL));
            Assert.That(steps.Select(e => e.Tick), Is.EqualTo(new[] { 0, 3, 6, 9, 12 }));
            Assert.That(steps.All(e => e.Amount == CHARGE_STEP_TICKS), Is.True);
            Assert.That(Only(result, BattleEventType.ChargeStarted).Amount, Is.EqualTo(CHARGE_STEP_TICKS));
        }

        [Test]
        public void ARaiderStopsInTheCellBeforeTheFirstEnemyInItsLane()
        {
            BattleResult result = Charge(Place(Raider(), 1, 0), Place(Statue(), 0, 4), Place(Statue(), 0, 5));

            Assert.That(Only(result, BattleEventType.ChargeStarted).To, Is.EqualTo(new Cell(0, 3)));
            Assert.That(Only(result, BattleEventType.ChargeEnded).To, Is.EqualTo(new Cell(0, 3)));
            Assert.That(ChargeSteps(result).Last().To, Is.EqualTo(new Cell(0, 3)));
        }

        [Test]
        public void AnEnemyInTheFrontRowOfTheLaneMeansItStopsInItsOwnFrontRow()
        {
            BattleResult result = Charge(Place(Raider(), 1, 0), Place(Statue(), 0, 3));

            Assert.That(Only(result, BattleEventType.ChargeEnded).To, Is.EqualTo(new Cell(0, 2)));
        }

        [Test]
        public void ARaiderNearerTheRightEdgeUsesTheLastColumn()
        {
            BattleResult result = Charge(Place(Raider(), 5, 1), Place(Statue(), 3, 4));

            Assert.That(Only(result, BattleEventType.ChargeStarted).To, Is.EqualTo(new Cell(6, 5)));
        }

        [Test]
        public void AfterTheChargeTheRaiderFightsAsNormal()
        {
            BattleResult result = Charge(Place(Raider(), 1, 0), Place(Statue(), 0, 4));

            int chargeEnd = Only(result, BattleEventType.ChargeEnded).Tick;
            List<BattleEvent> attacks = EventsOf(result, BattleEventType.Attacked, RAIDER);

            Assert.That(attacks, Is.Not.Empty, "it attacks the statue it stopped in front of");
            Assert.That(attacks.All(e => e.Tick >= chargeEnd && e.OtherUnitId == 1), Is.True, "and not before the charge is over");
        }

        [Test]
        public void ARaiderNeverAttacksWhileItIsCharging()
        {
            BattleResult result = Charge(Place(Raider(), 1, 0), Place(Statue(), 0, 4));

            int firstAttack = EventsOf(result, BattleEventType.Attacked, RAIDER).Min(e => e.Tick);
            int lastStep = ChargeSteps(result).Max(e => e.Tick);

            Assert.That(firstAttack, Is.GreaterThan(lastStep));
        }

        [Test]
        public void ATieBetweenTheEdgesGoesToTheOneWithFewerEnemiesInIt()
        {
            BattleResult toTheRight = Charge(Place(Raider(), 3, 1), Place(Statue(), 0, 4), Place(Statue(), 3, 4));
            BattleResult toTheLeft = Charge(Place(Raider(), 3, 1), Place(Statue(), 6, 4), Place(Statue(), 6, 5), Place(Statue(), 0, 4));

            Assert.That(Only(toTheRight, BattleEventType.ChargeStarted).To.Column, Is.EqualTo(6), "one enemy in column 0, none in column 6");
            Assert.That(Only(toTheLeft, BattleEventType.ChargeStarted).To.Column, Is.EqualTo(0), "two enemies in column 6, one in column 0");
        }

        [Test]
        public void ATieWithEqualEnemyCountsTakesColumnZeroForBothTeams()
        {
            BattleResult a = Charge(Place(Raider(), 3, 1), Place(Statue(), 2, 4));
            BattleResult b = Fight(TeamOf(Place(Statue(), 2, 1)), TeamOf(Place(Raider(), 3, 4)));

            Assert.That(Only(a, BattleEventType.ChargeStarted).To, Is.EqualTo(new Cell(0, 5)));
            Assert.That(Only(b, BattleEventType.ChargeStarted, 1).To, Is.EqualTo(new Cell(0, 0)), "team B charges toward row 0, down the same column 0");
        }

        [Test]
        public void ATeamBRaiderChargesTowardTheOtherEndOfTheBoard()
        {
            BattleResult result = Fight(TeamOf(Place(Statue(), 3, 1)), TeamOf(Place(Raider(), 5, 4)));

            Assert.That(Only(result, BattleEventType.ChargeStarted, 1).To, Is.EqualTo(new Cell(6, 0)));
            Assert.That(ChargeSteps(result, 1).Select(e => e.To), Is.EqualTo(new[] { new Cell(6, 4), new Cell(6, 3), new Cell(6, 2), new Cell(6, 1), new Cell(6, 0) }));
        }

        [Test]
        public void AUnitInTheWayEndsTheChargeWhereTheRaiderStands()
        {
            BattleResult result = Fight(TeamOf(Place(Raider(), 1, 0), Place(Statue(), 0, 2)), TeamOf(Place(Statue(), 3, 4)));

            Assert.That(Only(result, BattleEventType.ChargeEnded).To, Is.EqualTo(new Cell(0, 1)), "it reaches the edge, steps forward once and finds its own ally in the lane");
        }

        [Test]
        public void ARaiderStepsForwardRoundAnAllyThatBlocksTheSidewaysStep()
        {
            BattleResult result = Fight(TeamOf(Place(Raider(), 2, 0), Place(Statue(), 1, 0)), TeamOf(Place(Statue(), 3, 4)));

            Assert.That(ChargeSteps(result).First().To, Is.EqualTo(new Cell(1, 1)), "the cell beside it is taken, so it steps diagonally forward");
            Assert.That(Only(result, BattleEventType.ChargeEnded).To, Is.EqualTo(new Cell(0, 5)));
        }

        [Test]
        public void ARaiderWithNoOpenStepNeverStartsAndFightsAsNormal()
        {
            BattleResult result = Fight(TeamOf(Place(Raider(), 1, 0), Place(Statue(), 0, 0), Place(Statue(), 0, 1)), TeamOf(Place(Statue(), 3, 4)));

            Assert.That(EventsOf(result, BattleEventType.ChargeStarted), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.ChargeEnded), Is.Empty);
            Assert.That(ChargeSteps(result), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Moved, RAIDER), Is.Not.Empty, "it walks like any other unit");
        }

        [Test]
        public void ARaiderAlreadyOnTheStopCellDoesNotCharge()
        {
            BattleResult result = Charge(Place(Raider(), 0, 2), Place(Statue(), 0, 3));

            Assert.That(EventsOf(result, BattleEventType.ChargeStarted), Is.Empty);
            Assert.That(ChargeSteps(result), Is.Empty);
        }

        [Test]
        public void AChargeHappensOncePerFight()
        {
            BattleResult result = Charge(Place(Raider(), 1, 0), Place(Statue(), 0, 4));

            Assert.That(EventsOf(result, BattleEventType.ChargeStarted).Count, Is.EqualTo(1));
            Assert.That(EventsOf(result, BattleEventType.ChargeEnded).Count, Is.EqualTo(1));
        }

        [Test]
        public void TwoRaidersOnOppositeTeamsChargingTheSameLaneMeetAndFightAsNormal()
        {
            BattleResult result = Fight(TeamOf(Place(Raider(), 0, 1)), TeamOf(Place(Raider(), 0, 4)));

            Assert.That(EventsOf(result, BattleEventType.ChargeEnded).Count, Is.EqualTo(2));
            Assert.That(result.Events.Any(e => e.Type == BattleEventType.Attacked), Is.True);
        }

        [Test]
        public void MirroredRaidersChargeAsMirrorImages()
        {
            TeamSetup teamA = TeamOf(Place(Raider(), 1, 1), Place(Raider(), 5, 2), Place(Statue(), 3, 0), Place(Raider(), 3, 1));
            BattleResult result = Fight(teamA, Mirror(teamA));

            Assert.That(result.Winner, Is.EqualTo(BattleWinner.Draw));
            Assert.That(EventsOf(result, BattleEventType.ChargeStarted).Count, Is.EqualTo(6));
            CollectionAssert.AreEqual(
                result.Events.Select(e => Describe(e, e.UnitId, e.OtherUnitId, e.From, e.To)).OrderBy(s => s, System.StringComparer.Ordinal).ToList(),
                result.Events.Select(e => DescribeMirrored(result, e, 4)).OrderBy(s => s, System.StringComparer.Ordinal).ToList());
        }

        [Test]
        public void TheSameChargeFightReplaysIdentically()
        {
            TeamSetup teamA = TeamOf(Place(Raider(), 1, 1), Place(Raider(), 5, 2));
            TeamSetup teamB = TeamOf(Place(Statue(), 0, 4), Place(Raider(), 3, 4), Place(Statue(), 6, 3));

            Assert.That(EventHash.Compute(Fight(teamA, teamB, 9).Events), Is.EqualTo(EventHash.Compute(Fight(teamA, teamB, 9).Events)));
        }
    }
}
