using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Rime Burst: once per fight per Frostcaller, the first tick a living enemy is next to it, every enemy next to it (diagonals
    /// included) is frozen for 30 ticks. A frozen unit can't move, attack or cast, like a stunned one; it has its own status kind
    /// so playback shows ice instead of stars. The burst does no damage.
    /// </summary>
    public class RimBurstTests
    {
        private const int FROST = 0;
        private static readonly BattleEventType FROZEN = BattleEventType.StatusApplied;

        private static System.Collections.Generic.List<BattleEvent> Freezes(BattleResult result)
        {
            return EventsOf(result, FROZEN).Where(e => e.Status == StatusKind.Freeze).ToList();
        }

        /// <summary>The Frostcaller at (3, 2) with walkers on both diagonals of the cell in front of it, one two cells away and one far away.</summary>
        private static BattleResult FrostWithEnemies()
        {
            TeamSetup teamA = TeamOf(Place(Frost(), 3, 2));
            TeamSetup teamB = TeamOf(Place(Walker(), 2, 3), Place(Walker(), 4, 3), Place(Walker(), 3, 5), Place(Walker(), 6, 5));
            return Fight(teamA, teamB);
        }

        [Test]
        public void EveryEnemyNextToTheFrostcallerIsFrozenOnTheFirstTickOneIsThere()
        {
            BattleResult result = FrostWithEnemies();

            var freezes = Freezes(result);

            Assert.That(freezes.Select(e => e.UnitId), Is.EqualTo(new[] { 1, 2 }), "the two walkers beside it; the one at (3, 5) is two cells away after its step, the one at (6, 5) far off");
            Assert.That(freezes.All(e => e.Tick == 0 && e.OtherUnitId == FROST && e.Amount == SimulationRules.RIME_BURST_FREEZE_TICKS), Is.True);
        }

        [Test]
        public void TheBurstHappensOnceAFight()
        {
            // The other walkers arrive next to the Frostcaller later; they are not frozen.
            Assert.That(Freezes(FrostWithEnemies()).Count, Is.EqualTo(2));
        }

        [Test]
        public void AFrozenUnitCannotAttackForExactlyThirtyTicks()
        {
            BattleResult result = FrostWithEnemies();

            BattleEvent freeze = Freezes(result).First(e => e.UnitId == 1);
            BattleEvent ended = EventsOf(result, BattleEventType.StatusEnded, 1).First(e => e.Status == StatusKind.Freeze);
            var attacks = EventsOf(result, BattleEventType.Attacked, 1).Select(e => e.Tick).ToList();

            Assert.That(ended.Tick, Is.EqualTo(freeze.Tick + SimulationRules.RIME_BURST_FREEZE_TICKS));
            Assert.That(attacks.Where(t => t > freeze.Tick && t <= ended.Tick), Is.Empty, "no attack while frozen");
            Assert.That(attacks.First(), Is.EqualTo(ended.Tick + 1), "it acts again on the tick after the freeze ends");
        }

        [Test]
        public void AFrozenUnitCannotCastUntilItThaws()
        {
            // The enemy caster beside the Frostcaller would cast on tick 30 (its mana is full from tick 30 on); frozen on ticks 1 to 30 it casts on 31.
            TeamSetup teamA = TeamOf(Place(Frost(), 3, 2));
            TeamSetup teamB = TeamOf(Place(Caster(LaneBolt(1)), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(EventsOf(result, BattleEventType.Cast, 1).First().Tick, Is.EqualTo(SimulationRules.RIME_BURST_FREEZE_TICKS + 1));
        }

        [Test]
        public void ABurstDoesNoDamage()
        {
            BattleResult result = FrostWithEnemies();

            Assert.That(EventsOf(result, BattleEventType.Damaged).Where(e => e.Tick == 0), Is.Empty);
        }

        [Test]
        public void TheBurstWaitsForTheFirstEnemyToReachTheFrostcaller()
        {
            // A Frostcaller that shoots from where it stands; a lone walker steps to (3, 4) on tick 0 and to (3, 3), next to it, on tick 10.
            TeamSetup teamA = TeamOf(Place(Frost(attackRange: 6), 3, 2));
            TeamSetup teamB = TeamOf(Place(Walker(), 3, 5));

            BattleResult result = Fight(teamA, teamB);

            var freezes = Freezes(result);
            Assert.That(freezes.Select(e => (e.Tick, e.UnitId)), Is.EqualTo(new[] { (10, 1) }));
        }

        [Test]
        public void AFrostcallerThatNoEnemyReachesNeverBursts()
        {
            TeamSetup teamA = TeamOf(Place(Frost(attackRange: 6), 0, 0));
            TeamSetup teamB = TeamOf(Place(Statue(), 6, 5));

            Assert.That(Freezes(Fight(teamA, teamB)), Is.Empty);
        }

        [Test]
        public void TwoFrostcallersEachBurstOnce()
        {
            TeamSetup teamA = TeamOf(Place(Frost(), 1, 2), Place(Frost(), 5, 2));
            TeamSetup teamB = TeamOf(Place(Walker(), 1, 3), Place(Walker(), 5, 3));

            BattleResult result = Fight(teamA, teamB);

            var freezes = Freezes(result);
            Assert.That(freezes.Select(e => (e.OtherUnitId, e.UnitId)).OrderBy(pair => pair.OtherUnitId), Is.EqualTo(new[] { (0, 2), (1, 3) }));
        }

        [Test]
        public void ARimeBurstFightPlaysOutTheSameEveryTime()
        {
            uint hash = EventHash.Compute(FrostWithEnemies().Events);

            Assert.That(EventHash.Compute(FrostWithEnemies().Events), Is.EqualTo(hash));
        }
    }
}
