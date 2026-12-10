using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Hollow: Hollow units heal whenever any unit falls; (4) below half HP, they take a quarter less damage from hits.</summary>
    public class HollowTests
    {
        private const int HOLLOW = 0;
        private const int HEAL = TestUnits.BIG_HP * TraitRules.HOLLOW_HEAL_PERCENT / 100;

        /// <summary>Two team A shooters at half HP one-shot a weak enemy on their first attack (tick 10); a second enemy keeps the fight going.</summary>
        private static BattleResult EnemyFalls(UnitOrigin secondOrigin)
        {
            TeamSetup teamA = TeamOf(Place(Unit("Shade", UnitOrigin.Hollow, damage: 20), 3, 0).StartingAtHalfHp(),
                Place(Unit("Wraith", secondOrigin, damage: 20), 2, 0).StartingAtHalfHp());
            TeamSetup teamB = TeamOf(Place(Unit("Weak", UnitOrigin.None, maxHp: 10), 3, 4), Place(Unit("Stout", UnitOrigin.None), 6, 5));
            return Fight(teamA, teamB);
        }

        [Test]
        public void TwoHollowUnitsHealWhenAnyUnitFalls()
        {
            BattleResult result = EnemyFalls(UnitOrigin.Hollow);

            int deathTick = EventsOf(result, BattleEventType.Died, 2).Single().Tick;
            var heals = EventsOf(result, BattleEventType.Healed).Where(e => e.Tick == deathTick + 1).ToList();

            Assert.That(heals.Select(e => e.UnitId), Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(heals.All(e => e.OtherUnitId == e.UnitId && e.Amount == HEAL), Is.True);
        }

        [Test]
        public void OneHollowUnitDoesNotHeal()
        {
            BattleResult result = EnemyFalls(UnitOrigin.None);

            Assert.That(EventsOf(result, BattleEventType.Died, 2), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.Healed), Is.Empty);
        }

        /// <summary>A 100 HP Hollow unit in front of an enemy that hits for 20 every second (ticks 10, 30, ...); the other team A units are far away.</summary>
        private static BattleResult HollowTakesHits(int fillers)
        {
            return Fight(TeamA(UnitOrigin.Hollow, fillers, Place(Unit("Shade", UnitOrigin.Hollow, maxHp: 100), 3, 2)),
                TeamOf(Place(ProtectionUnits.Hitter(20), 3, 3)));
        }

        private static int[] HitsTaken(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Damaged, HOLLOW).Select(e => e.Amount).ToArray();
        }

        [Test]
        public void FourHollowUnitsTakeAQuarterLessFromHitsOnlyBelowHalfHpAndNeverSave()
        {
            BattleResult result = HollowTakesHits(3);
            int veiled = 20 * (100 - TraitRules.HOLLOW_VEIL_PERCENT) / 100;

            // 100 -> 80 -> 60 -> 40 at full hits; below half from then on: 40 -> 25 -> 10 -> falls.
            Assert.That(HitsTaken(result), Is.EqualTo(new[] { 20, 20, 20, veiled, veiled, veiled }));
            Assert.That(EventsOf(result, BattleEventType.Saved), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Died, HOLLOW), Has.Count.EqualTo(1));
        }

        [Test]
        public void ThreeHollowUnitsTakeFullHitsBelowHalfHp()
        {
            BattleResult result = HollowTakesHits(2);

            Assert.That(HitsTaken(result), Is.EqualTo(new[] { 20, 20, 20, 20, 20 }));
        }
    }
}
