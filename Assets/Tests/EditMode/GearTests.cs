using System;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Gear: each of the 9 normal stats, stacking, and how gear meets Wounded, Rage, Thorns and poison. Percent buffs apply
    /// after rank scaling and round down.
    /// </summary>
    public class GearTests
    {
        private static GearPiece Piece(GearStat stat, int amount)
        {
            return new GearPiece("gear.test.name", GearKind.Normal, new GearBuff(stat, amount));
        }

        private static BattleUnit Geared(UnitDefinition definition, int rank, params GearPiece[] gear)
        {
            return new BattleUnit(0, Team.TeamA, new UnitPlacement(definition, rank, new Cell(3, 1), false, gear));
        }

        private static AbilityDefinition Smash(int damage)
        {
            return new AbilityDefinition("Smash", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, damage));
        }

        [Test]
        public void AttackDamageGearRaisesAttackDamageAfterRankScalingRoundingDown()
        {
            // Rank 2: 100 becomes 125, then +15% is 143.75.
            BattleUnit unit = Geared(TestUnits.Melee(attackDamage: 100), 2, Piece(GearStat.AttackDamage, 15));

            Assert.That(unit.AttackDamage, Is.EqualTo(143));
        }

        [Test]
        public void AttackSpeedGearShortensTheAttackIntervalAndTheFirstCooldown()
        {
            // 20 * 100 / 115 = 17.39.
            BattleUnit unit = Geared(TestUnits.Melee(attackInterval: 20), 1, Piece(GearStat.AttackSpeed, 15));

            Assert.That(unit.BaseAttackInterval, Is.EqualTo(17));
            Assert.That(unit.AttackIntervalAt(0), Is.EqualTo(17));
            Assert.That(unit.AttackCooldown, Is.EqualTo(8));
        }

        [Test]
        public void CritSoonerGearMakesEveryThirdAttackCritInsteadOfEveryFourth()
        {
            var attacker = TestUnits.Melee(attackDamage: 100, critEvery: 4);
            TeamSetup teamA = TeamOf(Place(attacker, 3, 2, gear: new[] { Piece(GearStat.CritSooner, 1) }));

            BattleResult result = Fight(teamA, TeamOf(Place(TestUnits.Melee(), 3, 3)));

            var hits = EventsOf(result, BattleEventType.Damaged, 1).Where(e => e.OtherUnitId == 0).Take(6).ToList();
            Assert.That(hits.Select(e => e.IsCrit), Is.EqualTo(new[] { false, false, true, false, false, true }));
        }

        [Test]
        public void CritSoonerNeverGoesBelowEverySecondAttack()
        {
            BattleUnit unit = Geared(TestUnits.Melee(critEvery: 3), 1, Piece(GearStat.CritSooner, 5));

            Assert.That(unit.CritEvery, Is.EqualTo(SimulationRules.MIN_CRIT_EVERY));
        }

        [Test]
        public void AWhetstoneMakesANeverCritUnitCritEveryFifthAttack()
        {
            var attacker = TestUnits.Melee(attackDamage: 100, critEvery: 0);
            TeamSetup teamA = TeamOf(Place(attacker, 3, 2, gear: new[] { Piece(GearStat.CritSooner, 1) }));

            BattleResult result = Fight(teamA, TeamOf(Place(TestUnits.Melee(), 3, 3)));

            var hits = EventsOf(result, BattleEventType.Damaged, 1).Where(e => e.OtherUnitId == 0).Take(10).ToList();
            Assert.That(hits.Select(e => e.IsCrit), Is.EqualTo(new[] { false, false, false, false, true, false, false, false, false, true }));
        }

        [Test]
        public void MaxHpGearRaisesMaxHpAndTheStartingHp()
        {
            BattleUnit unit = Geared(TestUnits.Melee(maxHp: 1000), 1, Piece(GearStat.MaxHp, 15));

            Assert.That(unit.MaxHp, Is.EqualTo(1150));
            Assert.That(unit.Hp, Is.EqualTo(1150));
        }

        [Test]
        public void AWoundedUnitWithAStoutBeltStartsAtHalfItsGearedMaxHp()
        {
            var placement = new UnitPlacement(TestUnits.Melee(maxHp: 1000), 1, new Cell(3, 1), true, new[] { Piece(GearStat.MaxHp, 15) });

            var unit = new BattleUnit(0, Team.TeamA, placement);

            Assert.That(unit.Hp, Is.EqualTo(575));
        }

        [Test]
        public void ArmorGearAddsFlatArmorThatHexHalvesWithTheUnitsOwn()
        {
            BattleUnit unit = Geared(TestUnits.Melee(armor: 10), 1, Piece(GearStat.Armor, 20));

            Assert.That(unit.ArmorAt(0), Is.EqualTo(30));
            unit.Status.Apply(StatusKind.Hex, 0, 40);
            Assert.That(unit.ArmorAt(10), Is.EqualTo(15));
        }

        [Test]
        public void MagicResistGearAddsFlatMagicResistThatHexHalvesWithTheUnitsOwn()
        {
            BattleUnit unit = Geared(Statue(magicResist: 10), 1, Piece(GearStat.MagicResist, 20));

            Assert.That(unit.MagicResistAt(0), Is.EqualTo(30));
            unit.Status.Apply(StatusKind.Hex, 0, 40);
            Assert.That(unit.MagicResistAt(10), Is.EqualTo(15));
        }

        [Test]
        public void MovePowerGearRaisesAbilityDamage()
        {
            UnitDefinition caster = Caster(Smash(100));
            TeamSetup teamA = TeamOf(Place(caster, 3, 0, gear: new[] { Piece(GearStat.MovePower, 50) }));

            BattleResult result = Fight(teamA, TeamOf(Place(Statue(), 3, 3)));

            BattleEvent cast = EventsOf(result, BattleEventType.Cast, 0).First();
            var castHit = EventsOf(result, BattleEventType.Damaged, 1).First(e => e.Tick == cast.Tick && e.OtherUnitId == 0);
            Assert.That(castHit.Amount, Is.EqualTo(150));
        }

        [Test]
        public void MovePowerScalesAfterRankRoundingDown()
        {
            // Rank 2: 100 becomes 125, then +15% is 143.75.
            BattleUnit unit = Geared(TestUnits.Melee(), 2, Piece(GearStat.MovePower, 15));

            Assert.That(unit.MoveAmount(100), Is.EqualTo(143));
        }

        [Test]
        public void ARunestoneRaisesThornsDamage()
        {
            // The Bramblekin's thorns are 12; +50% move power makes them 18.
            TeamSetup teamA = TeamOf(Place(TestUnits.Melee(attackDamage: 30), 3, 2));
            TeamSetup teamB = TeamOf(Place(TestUnits.Bramblekin(), 3, 3, gear: new[] { Piece(GearStat.MovePower, 50) }));

            BattleResult result = Fight(teamA, teamB);

            var thorns = EventsOf(result, BattleEventType.Damaged, 0).Where(e => e.IsThorns).ToList();
            Assert.That(thorns, Is.Not.Empty);
            Assert.That(thorns.Select(e => e.Amount), Is.All.EqualTo(18));
        }

        [Test]
        public void StartingManaGearFillsPartOfTheManaBar()
        {
            BattleUnit unit = Geared(TestUnits.Melee(maxMana: 100, ability: Smash(10)), 1, Piece(GearStat.StartingMana, 30));

            Assert.That(unit.Mana, Is.EqualTo(30));
        }

        [Test]
        public void AManaVialDoesNothingOnAUnitWithoutAnAbility()
        {
            BattleUnit unit = Geared(TestUnits.Melee(maxMana: 100), 1, Piece(GearStat.StartingMana, 30));

            Assert.That(unit.Mana, Is.EqualTo(0));
        }

        [Test]
        public void LifestealGearHealsAShareOfBasicAttackDamage()
        {
            // A wounded attacker hits for 100 and heals 15 of it each time.
            var attacker = TestUnits.Melee(attackDamage: 100, critEvery: 0);
            var placement = new UnitPlacement(attacker, 1, new Cell(3, 2), true, new[] { Piece(GearStat.Lifesteal, 15) });

            BattleResult result = Fight(TeamOf(placement), TeamOf(Place(Statue(), 3, 3)));

            var heals = EventsOf(result, BattleEventType.Healed, 0).Where(e => e.OtherUnitId == 0).ToList();
            Assert.That(heals, Is.Not.Empty);
            Assert.That(heals.Select(e => e.Amount), Is.All.EqualTo(15));
        }

        [Test]
        public void LifestealHealsFromPoisonPulses()
        {
            // The poisoner casts on tick 300; its 40-damage pulses on 320 to 380 each heal it 6 (15%). Its 1-damage attacks heal nothing.
            UnitDefinition poisoner = Caster(Blight(40), attackInterval: 200);
            var placement = new UnitPlacement(poisoner, 1, new Cell(3, 0), true, new[] { Piece(GearStat.Lifesteal, 15) });

            BattleResult result = Fight(TeamOf(placement), TeamOf(Place(Statue(), 3, 3)));

            var heals = EventsOf(result, BattleEventType.Healed, 0).Where(e => e.OtherUnitId == 0 && e.Tick <= 380).ToList();
            Assert.That(heals.Select(e => e.Tick), Is.EqualTo(new[] { 320, 340, 360, 380 }));
            Assert.That(heals.Select(e => e.Amount), Is.All.EqualTo(6));
        }

        [Test]
        public void TwoPiecesOfTheSameKindStack()
        {
            BattleUnit unit = Geared(TestUnits.Melee(attackDamage: 100), 1, Piece(GearStat.AttackDamage, 15), Piece(GearStat.AttackDamage, 15));

            Assert.That(unit.AttackDamage, Is.EqualTo(130));
        }

        [Test]
        public void SwiftBowAndRageTogetherHalveTheGearedInterval()
        {
            // 22 * 100 / 115 = 19.13, halved while enraged.
            BattleUnit unit = Geared(TestUnits.Berserker(), 1, Piece(GearStat.AttackSpeed, 15));
            Assert.That(unit.AttackIntervalAt(0), Is.EqualTo(19));

            unit.Hp = 1;

            Assert.That(unit.IsEnraged, Is.True);
            Assert.That(unit.AttackIntervalAt(0), Is.EqualTo(9));
        }

        [Test]
        public void MoreThanThreePiecesThrow()
        {
            GearPiece[] gear = Enumerable.Repeat(Piece(GearStat.Armor, 1), SimulationRules.MAX_GEAR_PIECES + 1).ToArray();

            Assert.Throws<ArgumentOutOfRangeException>(() => new UnitPlacement(TestUnits.Melee(), 1, new Cell(3, 1), false, gear));
        }
    }
}
