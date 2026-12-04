using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Deadeye: each basic attack goes to the enemy with the fewest HP (the number, not the fraction) in range, ties by the usual
    /// order (front-most row, then lowest column); with no one in range it moves and targets as usual; and it deals double damage
    /// to a target whose HP is below 30% of its max at the moment of the hit.
    /// </summary>
    public class DeadeyeTests
    {
        private const int SNIPER = 0;

        private static int[] AttackTargets(BattleResult result, int attacker = SNIPER, int count = 3)
        {
            return EventsOf(result, BattleEventType.Attacked, attacker).Take(count).Select(e => e.OtherUnitId).ToArray();
        }

        [Test]
        public void ADeadeyeShootsTheEnemyWithTheFewestHpInRange()
        {
            // Unit 1 is nearest (row 3) and has 500 HP; unit 2 has 200 and unit 3 has 300. The statues never shoot back.
            TeamSetup teamA = TeamOf(Place(Sniper(damage: 1), 3, 0));
            TeamSetup teamB = TeamOf(Place(Statue(maxHp: 500), 3, 3), Place(Statue(maxHp: 200), 3, 5), Place(Statue(maxHp: 300), 0, 4));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(AttackTargets(result), Is.EqualTo(new[] { 2, 2, 2 }), "the 200 HP statue, though the 500 HP one is nearest");
        }

        [Test]
        public void ItComparesHpNotTheFractionOfMaxHp()
        {
            // A 400 HP statue started at half is at 200 HP (half) and a full 150 HP statue is at 150 HP (all of it): the 150 is the fewest.
            TeamSetup teamA = TeamOf(Place(Sniper(damage: 1), 3, 0));
            var wounded = new UnitPlacement(Statue(maxHp: 400), 1, new Cell(3, 3)).StartingAtHalfHp();
            TeamSetup teamB = TeamOf(wounded, Place(Statue(maxHp: 150), 3, 5));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(AttackTargets(result, count: 1), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void ItSwitchesToAnotherEnemyOnceThatOneHasFewerHp()
        {
            // 100 damage a hit: the 250 HP statue drops to 150, then 50, while the 180 HP statue is the fewest only in between.
            TeamSetup teamA = TeamOf(Place(Sniper(damage: 100), 3, 0));
            TeamSetup teamB = TeamOf(Place(Statue(maxHp: 250), 3, 3), Place(Statue(maxHp: 180), 3, 5));

            BattleResult result = Fight(teamA, teamB);

            // 180 is fewer than 250, so the first hit goes to unit 2 (180 -> 80), then 80 < 250 again... until it is dead; then unit 1.
            Assert.That(AttackTargets(result, count: 4), Is.EqualTo(new[] { 2, 2, 1, 1 }));
        }

        [Test]
        public void TiesGoToTheFrontMostRowThenTheLowestColumn()
        {
            TeamSetup teamA = TeamOf(Place(Sniper(damage: 1), 3, 0));
            TeamSetup frontRow = TeamOf(Place(Statue(maxHp: 300), 5, 5), Place(Statue(maxHp: 300), 6, 3), Place(Statue(maxHp: 300), 2, 4));
            TeamSetup sameRow = TeamOf(Place(Statue(maxHp: 300), 4, 3), Place(Statue(maxHp: 300), 1, 3), Place(Statue(maxHp: 300), 2, 3));

            Assert.That(AttackTargets(Fight(teamA, frontRow), count: 1), Is.EqualTo(new[] { 2 }), "(6, 3) is in the row nearest the midline");
            Assert.That(AttackTargets(Fight(teamA, sameRow), count: 1), Is.EqualTo(new[] { 2 }), "(1, 3) has the lowest column of the row");
        }

        [Test]
        public void ADeadeyeWithNoEnemyInRangeMovesAndTargetsAsUsual()
        {
            TeamSetup teamA = TeamOf(Place(Sniper(damage: 1, attackRange: 2), 3, 0));
            TeamSetup teamB = TeamOf(Place(Statue(maxHp: 100), 3, 5), Place(Statue(maxHp: 900), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(EventsOf(result, BattleEventType.Moved, SNIPER), Is.Not.Empty, "nothing in range 2 at the start: it walks");
            Assert.That(EventsOf(result, BattleEventType.Moved, SNIPER).First().Tick, Is.EqualTo(0));
            Assert.That(AttackTargets(result, count: 1), Is.EqualTo(new[] { 2 }), "it walks toward the nearest enemy, the 900 HP statue at (3, 3), and shoots whoever is in range once there");
        }

        [Test]
        public void ADeadeyeDealsDoubleDamageBelowThirtyPercentOfMaxHp()
        {
            // A 1000 HP statue started at half, 500, takes 100 a hit: 500, 400, 300 (exactly 30%: not below), then 200 is below: a double hit of 200.
            TeamSetup teamA = TeamOf(Place(Sniper(damage: 100), 3, 0));
            TeamSetup teamB = TeamOf(new UnitPlacement(Statue(maxHp: 1000), 1, new Cell(3, 3)).StartingAtHalfHp());

            BattleResult result = Fight(teamA, teamB);

            var hits = EventsOf(result, BattleEventType.Damaged, 1);
            Assert.That(hits.Select(e => e.Amount), Is.EqualTo(new[] { 100, 100, 100, 200 }));
            Assert.That(hits.Select(e => e.IsExecute), Is.EqualTo(new[] { false, false, false, true }));
            Assert.That(EventsOf(result, BattleEventType.Died, 1), Is.Not.Empty);
        }

        [Test]
        public void TheDoubleDamageIsCutByArmorLikeAnyOther()
        {
            TeamSetup teamA = TeamOf(Place(Sniper(damage: 100), 3, 0));
            TeamSetup teamB = TeamOf(new UnitPlacement(Statue(maxHp: 1000, armor: 100), 1, new Cell(3, 3)).StartingAtHalfHp());

            BattleResult result = Fight(teamA, teamB);

            // 100 damage at 100 armor is 50 a hit: 500, 450, ... the double hit (200 base, 100 after armor) lands once HP is below 300.
            BattleEvent execute = EventsOf(result, BattleEventType.Damaged, 1).First(e => e.IsExecute);
            Assert.That(execute.Amount, Is.EqualTo(100));
        }

        [Test]
        public void AnOrdinaryShooterDealsNoDoubleDamage()
        {
            var shooter = new UnitDefinition("Shooter", TestUnits.BIG_HP, 100, attackRange: 6, critEvery: 0);
            TeamSetup teamB = TeamOf(new UnitPlacement(Statue(maxHp: 1000), 1, new Cell(3, 3)).StartingAtHalfHp());

            BattleResult result = Fight(TeamOf(Place(shooter, 3, 0)), teamB);

            Assert.That(EventsOf(result, BattleEventType.Damaged, 1).All(e => e.Amount == 100 && !e.IsExecute), Is.True);
        }

        [Test]
        public void TheFirstTargetPreviewAgreesWithTheFight()
        {
            TeamSetup teamA = TeamOf(Place(Sniper(damage: 1), 3, 0));
            TeamSetup teamB = TeamOf(Place(Statue(maxHp: 500), 3, 3), Place(Statue(maxHp: 200), 3, 5));

            Assert.That(FirstTargets.Of(teamA, teamB)[SNIPER], Is.EqualTo(2));
        }

        [Test]
        public void ADeadeyeFightPlaysOutTheSameEveryTime()
        {
            TeamSetup teamA = TeamOf(Place(Sniper(damage: 70), 3, 0), Place(Sniper(damage: 70, attackRange: 3), 5, 2));
            TeamSetup teamB = TeamOf(Place(Walker(), 3, 5), Place(Walker(), 4, 4), Place(Statue(maxHp: 300), 1, 3));

            uint hash = EventHash.Compute(Fight(teamA, teamB).Events);

            Assert.That(EventHash.Compute(Fight(teamA, teamB).Events), Is.EqualTo(hash));
        }
    }
}
