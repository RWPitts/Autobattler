using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>A Wounded unit starts its fight at half its max HP (rounded down, at least 1); nothing else about the fight changes.</summary>
    public class WoundedStartTests
    {
        [TestCase(1000, 500)]
        [TestCase(1001, 500)]
        [TestCase(3, 1)]
        [TestCase(2, 1)]
        [TestCase(1, 1)]
        public void TheStartingHpIsHalfRoundedDownAtLeastOne(int maxHp, int expected)
        {
            Assert.That(SimulationRules.WoundedStartHp(maxHp), Is.EqualTo(expected));
        }

        [Test]
        public void AWoundedUnitEndsAFightThatDoesNotKillItWithHalfTheHpLess()
        {
            var turret = TestUnits.Turret(maxHp: 100000);
            var enemy = TestUnits.Turret(attackDamage: 7);
            TeamSetup well = TeamOf(Place(turret, 3, 2));
            TeamSetup wounded = TeamOf(new UnitPlacement(turret, 1, new Cell(3, 2), null, true));
            TeamSetup them = TeamOf(Place(enemy, 3, 3));

            UnitFinalState healthy = Fight(well, them).Units[0];
            UnitFinalState hurt = Fight(wounded, them).Units[0];

            Assert.That(healthy.IsAlive && hurt.IsAlive, Is.True);
            Assert.That(hurt.MaxHp, Is.EqualTo(healthy.MaxHp), "the max HP is the same");
            Assert.That(healthy.Hp - hurt.Hp, Is.EqualTo(healthy.MaxHp - SimulationRules.WoundedStartHp(healthy.MaxHp)));
        }

        [Test]
        public void AWoundedUnitDiesSoonerThanAHealthyOne()
        {
            var tank = TestUnits.Melee(maxHp: 1000);
            var enemy = TestUnits.Turret(attackDamage: 100);
            TeamSetup them = TeamOf(Place(enemy, 3, 3));

            BattleResult healthy = Fight(TeamOf(Place(tank, 3, 2)), them);
            BattleResult hurt = Fight(TeamOf(new UnitPlacement(tank, 1, new Cell(3, 2), null, true)), them);

            Assert.That(hurt.EndTick, Is.LessThan(healthy.EndTick));
        }
    }
}
