using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Hollow: Hollow units heal whenever any unit falls; (4) once a fight, the first Hollow unit that would fall lives.</summary>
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

        /// <summary>A 50 HP Hollow unit in front of an enemy that hits for 100 every second (ticks 10, 30, ...); the other team A units are far away.</summary>
        private static BattleResult HollowTakesBigHits(int fillers, params UnitPlacement[] extra)
        {
            UnitPlacement[] placements = new[] { Place(Unit("Shade", UnitOrigin.Hollow, maxHp: 50), 3, 2) }.Concat(extra).ToArray();
            return Fight(TeamA(UnitOrigin.Hollow, fillers, placements), TeamOf(Place(ProtectionUnits.Hitter(100), 3, 3)));
        }

        [Test]
        public void FourHollowUnitsKeepTheFirstOneThatWouldFallUpOnce()
        {
            BattleResult result = HollowTakesBigHits(3);

            BattleEvent saved = EventsOf(result, BattleEventType.Saved).Single();

            Assert.That(saved.Tick, Is.EqualTo(10));
            Assert.That(saved.UnitId, Is.EqualTo(HOLLOW));
            Assert.That(saved.OtherUnitId, Is.EqualTo(HOLLOW));
            Assert.That(saved.Amount, Is.EqualTo(50 * TraitRules.HOLLOW_SAVE_HEAL_PERCENT / 100));
            Assert.That(EventsOf(result, BattleEventType.Died, HOLLOW).Single().Tick, Is.EqualTo(30), "the save is once a fight");
        }

        [Test]
        public void TheHollowSaveComesBeforeTheTeamsDeathWard()
        {
            BattleResult result = HollowTakesBigHits(3, Place(TestUnits.HighPriest(), 6, 0));
            int ward = 1;

            var saves = EventsOf(result, BattleEventType.Saved, HOLLOW).ToList();

            Assert.That(saves.Select(e => e.Tick).Take(2), Is.EqualTo(new[] { 10, 30 }));
            Assert.That(saves[0].OtherUnitId, Is.EqualTo(HOLLOW), "the Hollow save first");
            Assert.That(saves[1].OtherUnitId, Is.EqualTo(ward), "the Death Ward was still ready");
        }

        [Test]
        public void AHollowSaveDoesNotSetOffTheSavedUnitsWardGear()
        {
            // A Hollow High Priest: its own Death Ward saves it after the Hollow save does (ticks 10, then 30), and its gear fires
            // when its ward saves someone. Only the ward's save sets it off.
            var sigil = new GearPiece("gear.wardens_sigil.name", new GearAbility(GearTrigger.MoveFires, GearEffect.ShieldSelf, 80, 0, 0));
            var priest = new UnitDefinition("Priest", 50, 1, attackRange: 6, critEvery: 0, passive: UnitPassive.DeathWard, passiveAmount: 10,
                origin: UnitOrigin.Hollow);
            BattleResult result = Fight(TeamA(UnitOrigin.Hollow, 3, Place(priest, 3, 2, gear: new[] { sigil })), TeamOf(Place(ProtectionUnits.Hitter(100), 3, 3)));

            var saves = EventsOf(result, BattleEventType.Saved, HOLLOW).ToList();
            var fired = EventsOf(result, BattleEventType.GearFired, HOLLOW).Select(e => e.Tick).ToList();

            Assert.That(saves.Select(e => e.IsHollowSave), Is.EqualTo(new[] { true, false }));
            Assert.That(fired, Has.No.Member(saves[0].Tick), "the Hollow save");
            Assert.That(fired, Has.Member(saves[1].Tick), "the ward's own save");
        }

        [Test]
        public void ThreeHollowUnitsSaveNobody()
        {
            BattleResult result = HollowTakesBigHits(2);

            Assert.That(EventsOf(result, BattleEventType.Saved), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Died, HOLLOW).Single().Tick, Is.EqualTo(10));
        }
    }
}
