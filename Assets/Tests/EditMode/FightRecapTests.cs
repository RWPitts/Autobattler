using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    public class FightRecapTests
    {
        /// <summary>
        /// A hand-built fight: team A is unit 0 (a tank) and unit 1 (a healer), team B is unit 2. Unit 2 takes 20 + 30 (a crit)
        /// from unit 0 and 10 from unit 1 and dies on tick 45; unit 0 takes 30 from unit 2 and is healed for 25 by unit 1.
        /// </summary>
        private static BattleResult HandBuiltFight()
        {
            var units = new List<UnitFinalState>
            {
                new UnitFinalState(0, Team.TeamA, TestUnits.Tank(), 1, new Cell(3, 2), 595, 600, 0, true),
                new UnitFinalState(1, Team.TeamA, TestUnits.Healer(), 1, new Cell(3, 1), 300, 300, 0, true),
                new UnitFinalState(2, Team.TeamB, TestUnits.Archer(), 1, new Cell(3, 4), 0, 60, 0, false)
            };
            var events = new List<BattleEvent>
            {
                BattleEvent.Damaged(10, 2, 0, 20, false, DamageType.Physical),
                BattleEvent.Damaged(15, 0, 2, 30, false, DamageType.Physical),
                BattleEvent.Healed(20, 0, 1, 25),
                BattleEvent.Damaged(30, 2, 0, 30, true, DamageType.Physical),
                BattleEvent.Damaged(40, 2, 1, 10, false, DamageType.Magic),
                BattleEvent.Died(45, 2),
                BattleEvent.FightEnded(45, BattleWinner.TeamA)
            };
            return new BattleResult(BattleWinner.TeamA, 45, events, units);
        }

        [Test]
        public void TotalsMatchTheHandCountedEvents()
        {
            FightRecap recap = FightRecap.Build(HandBuiltFight());

            UnitRecap tank = recap.TeamA.Single(u => u.Id == 0);
            Assert.That((tank.DamageDealt, tank.DamageTaken, tank.HealingDone), Is.EqualTo((50, 30, 0)));

            UnitRecap healer = recap.TeamA.Single(u => u.Id == 1);
            Assert.That((healer.DamageDealt, healer.DamageTaken, healer.HealingDone), Is.EqualTo((10, 0, 25)));

            UnitRecap archer = recap.TeamB.Single();
            Assert.That((archer.DamageDealt, archer.DamageTaken, archer.HealingDone), Is.EqualTo((30, 60, 0)));
        }

        [Test]
        public void CritDamageCountsAtItsFullAmount()
        {
            FightRecap recap = FightRecap.Build(HandBuiltFight());

            Assert.That(recap.TeamA.Single(u => u.Id == 0).DamageDealt, Is.EqualTo(20 + 30));
        }

        [Test]
        public void ADeadUnitHasItsDeathTickAndSurvivorsHaveNone()
        {
            FightRecap recap = FightRecap.Build(HandBuiltFight());

            UnitRecap archer = recap.TeamB.Single();
            Assert.That(archer.DeathTick, Is.EqualTo(45));
            Assert.That(archer.Survived, Is.False);
            Assert.That(recap.TeamA.All(u => u.Survived && u.DeathTick == UnitRecap.NOT_DEAD), Is.True);
        }

        [Test]
        public void EachTeamIsSortedByDamageDealtMostFirst()
        {
            FightRecap recap = FightRecap.Build(HandBuiltFight());

            Assert.That(recap.TeamA.Select(u => u.Id), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(recap.TeamB.Select(u => u.Id), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void TiesInDamageKeepUnitIdOrder()
        {
            var units = new List<UnitFinalState>
            {
                new UnitFinalState(0, Team.TeamA, TestUnits.Tank(), 1, new Cell(0, 0), 600, 600, 0, true),
                new UnitFinalState(1, Team.TeamA, TestUnits.Archer(), 1, new Cell(1, 0), 300, 300, 0, true),
                new UnitFinalState(2, Team.TeamB, TestUnits.Mage(), 1, new Cell(0, 5), 0, 280, 0, false)
            };
            var events = new List<BattleEvent>
            {
                BattleEvent.Damaged(5, 2, 1, 40, false, DamageType.Physical),
                BattleEvent.Damaged(6, 2, 0, 40, false, DamageType.Physical),
                BattleEvent.Died(6, 2),
                BattleEvent.FightEnded(6, BattleWinner.TeamA)
            };

            FightRecap recap = FightRecap.Build(new BattleResult(BattleWinner.TeamA, 6, events, units));

            Assert.That(recap.TeamA.Select(u => u.Id), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void AUnitThatDealtMoreComesFirstEvenWithALaterId()
        {
            var units = new List<UnitFinalState>
            {
                new UnitFinalState(0, Team.TeamA, TestUnits.Tank(), 1, new Cell(0, 0), 600, 600, 0, true),
                new UnitFinalState(1, Team.TeamA, TestUnits.Archer(), 1, new Cell(1, 0), 300, 300, 0, true),
                new UnitFinalState(2, Team.TeamB, TestUnits.Mage(), 1, new Cell(0, 5), 0, 280, 0, false)
            };
            var events = new List<BattleEvent>
            {
                BattleEvent.Damaged(5, 2, 0, 10, false, DamageType.Physical),
                BattleEvent.Damaged(6, 2, 1, 70, false, DamageType.Physical),
                BattleEvent.Died(6, 2),
                BattleEvent.FightEnded(6, BattleWinner.TeamA)
            };

            FightRecap recap = FightRecap.Build(new BattleResult(BattleWinner.TeamA, 6, events, units));

            Assert.That(recap.TeamA.Select(u => u.Id), Is.EqualTo(new[] { 1, 0 }));
        }

        [Test]
        public void ARealFightsTotalsAddUpToItsDamageEvents()
        {
            // A turret hits 10, 10, 10, then a 15 crit (every 4th attack), then 10: 55 in all, enough to kill 55 HP.
            var shooter = TestUnits.Turret(attackDamage: 10);
            var target = TestUnits.Turret(maxHp: 55, attackDamage: 1);

            BattleResult result = Fight(TeamOf(Place(shooter, 3, 2)), TeamOf(Place(target, 3, 3)));
            FightRecap recap = FightRecap.Build(result);

            List<BattleEvent> hitsByShooter = EventsOf(result, BattleEventType.Damaged).Where(e => e.OtherUnitId == 0).ToList();
            Assert.That(hitsByShooter.Select(e => e.Amount), Is.EqualTo(new[] { 10, 10, 10, 15, 10 }));
            Assert.That(hitsByShooter.Select(e => e.IsCrit), Is.EqualTo(new[] { false, false, false, true, false }));

            UnitRecap shooterRecap = recap.TeamA.Single();
            UnitRecap targetRecap = recap.TeamB.Single();
            int hitsOnShooter = EventsOf(result, BattleEventType.Damaged).Count(e => e.UnitId == 0);
            Assert.That(shooterRecap.DamageDealt, Is.EqualTo(55));
            Assert.That(targetRecap.DamageTaken, Is.EqualTo(55));
            Assert.That(shooterRecap.DamageTaken, Is.EqualTo(hitsOnShooter));
            Assert.That(targetRecap.DamageDealt, Is.EqualTo(hitsOnShooter));
            Assert.That(shooterRecap.Survived, Is.True);
            Assert.That(targetRecap.DeathTick, Is.EqualTo(EventsOf(result, BattleEventType.Died).Single().Tick));
        }

        [Test]
        public void ARealFightsHealingTotalsTheHealedEvents()
        {
            // No class on the tank: a Paladin's own start shield would count as healing it did itself.
            var tank = new UnitDefinition("Tank", maxHp: 600, attackDamage: 20, armor: 40, magicResist: 20);
            var healer = TestUnits.Healer();
            var brute = TestUnits.Melee(attackDamage: 40, maxHp: 2000, classId: UnitDefinition.NO_CLASS);

            BattleResult result = Fight(TeamOf(Place(tank, 3, 2), Place(healer, 3, 0)), TeamOf(Place(brute, 3, 3)));
            FightRecap recap = FightRecap.Build(result);

            List<BattleEvent> heals = EventsOf(result, BattleEventType.Healed);
            Assert.That(heals, Is.Not.Empty, "The healer never healed, so this test checks nothing.");
            UnitRecap healerRecap = recap.TeamA.Single(u => u.Id == 1);
            Assert.That(healerRecap.HealingDone, Is.EqualTo(heals.Where(e => e.OtherUnitId == 1).Sum(e => e.Amount)));
            Assert.That(recap.TeamA.Single(u => u.Id == 0).HealingDone, Is.EqualTo(0));
            Assert.That(recap.TeamB.Single().HealingDone, Is.EqualTo(0));
        }
    }
}
