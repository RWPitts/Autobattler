using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ProtectionUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Guard: while it is alive, the Guard takes half of every hit aimed at the nearest ally behind it in its lane. Basic
    /// attacks go to the nearest enemy, which is never the unit behind a Guard, so these fights use a blast: it hits its
    /// target and every enemy next to it.
    /// </summary>
    public class GuardTests
    {
        private const int BLAST = 91;

        private static BattleResult Blasted(UnitPlacement front, UnitPlacement behind, params UnitPlacement[] others)
        {
            TeamSetup teamA = TeamOf(new[] { front, behind }.Concat(others).ToArray());
            return Fight(teamA, TeamOf(Place(Blaster(BLAST), 3, 4)));
        }

        private static int FirstCastTick(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Cast).First().Tick;
        }

        [Test]
        public void AGuardTakesHalfOfTheHitAimedAtTheAllyBehindItInItsLane()
        {
            BattleResult result = Blasted(Place(Guard(), 3, 2), Place(TestUnits.Turret(), 3, 1));

            int tick = FirstCastTick(result);
            BattleEvent guarded = EventsOf(result, BattleEventType.Guarded).First();
            var guardHits = EventsOf(result, BattleEventType.Damaged, 0).Where(e => e.Tick == tick).Select(e => e.Amount).ToList();
            BattleEvent allyHit = EventsOf(result, BattleEventType.Damaged, 1).First(e => e.Tick == tick);

            Assert.That(guarded.Tick, Is.EqualTo(tick));
            Assert.That(guarded.UnitId, Is.EqualTo(0));
            Assert.That(guarded.OtherUnitId, Is.EqualTo(1));
            Assert.That(guarded.Amount, Is.EqualTo(BLAST / 2), "the Guard's half, rounded down");
            Assert.That(allyHit.Amount, Is.EqualTo(BLAST - BLAST / 2), "the ally keeps the rest");
            Assert.That(guardHits, Is.EquivalentTo(new[] { BLAST, BLAST / 2 }), "the blast's own hit on the Guard, and the half it took");
            Assert.That(allyHit.OtherUnitId, Is.EqualTo(2), "the blaster still gets the credit for the hit");
        }

        [Test]
        public void AGuardInAnotherLaneGuardsNoOne()
        {
            // The wall in column 3 is the blast's target; the Guard in column 4 is next to it, but not in the ally's lane.
            BattleResult result = Blasted(Place(TestUnits.Turret(), 3, 2), Place(TestUnits.Turret(), 3, 1), Place(Guard(), 4, 2));

            Assert.That(EventsOf(result, BattleEventType.Guarded), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Damaged, 1).First().Amount, Is.EqualTo(BLAST));
        }

        [Test]
        public void AGuardDoesNotGuardTheAllyInFrontOfIt()
        {
            BattleResult result = Blasted(Place(TestUnits.Turret(), 3, 2), Place(Guard(), 3, 1));

            Assert.That(EventsOf(result, BattleEventType.Guarded), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Damaged, 0).First(e => e.Tick == FirstCastTick(result)).Amount, Is.EqualTo(BLAST));
        }

        [Test]
        public void OnlyTheNearestAllyInFrontCanGuard()
        {
            // A plain unit stands between the Guard and the ally: the plain unit is the nearest ally in front, so the Guard guards no one.
            BattleResult result = Blasted(Place(Guard(), 3, 2), Place(TestUnits.Turret(), 3, 0), Place(TestUnits.Turret(), 3, 1));

            Assert.That(EventsOf(result, BattleEventType.Guarded).All(e => e.OtherUnitId == 2), Is.True, "only the unit right behind the Guard is guarded");
            Assert.That(EventsOf(result, BattleEventType.Damaged, 1), Is.Empty, "the unit behind that one is out of the blast and out of reach");
        }

        [Test]
        public void AGuardThatHasFallenGuardsNoOne()
        {
            // The Guard has 60 HP: the blast's 91 takes it to 0 before the hit on the ally lands, so it takes no share.
            BattleResult result = Blasted(Place(Guard(60), 3, 2), Place(TestUnits.Turret(), 3, 1));

            Assert.That(EventsOf(result, BattleEventType.Guarded), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Damaged, 1).First(e => e.Tick == FirstCastTick(result)).Amount, Is.EqualTo(BLAST));
        }

        [Test]
        public void TheGuardsShareIsNotMitigatedAgainByItsOwnArmor()
        {
            var armoredGuard = new UnitDefinition("Guard", TestUnits.BIG_HP, 1, armor: 100, magicResist: 100, attackRange: 6, critEvery: 0, passive: UnitPassive.Guard);
            BattleResult result = Blasted(Place(armoredGuard, 3, 2), Place(TestUnits.Turret(), 3, 1));

            Assert.That(EventsOf(result, BattleEventType.Guarded).First().Amount, Is.EqualTo(BLAST / 2));
        }

        [Test]
        public void AGuardFightPlaysOutTheSameEveryTime()
        {
            uint first = EventHash.Compute(Blasted(Place(Guard(), 3, 2), Place(TestUnits.Turret(), 3, 1)).Events);

            Assert.That(EventHash.Compute(Blasted(Place(Guard(), 3, 2), Place(TestUnits.Turret(), 3, 1)).Events), Is.EqualTo(first));
        }
    }
}
