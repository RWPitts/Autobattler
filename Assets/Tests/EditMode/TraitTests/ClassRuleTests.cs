using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Which units have a class rule and which an upgrade: the class decides, never the team, and the upgrade needs level 11.</summary>
    public class ClassRuleTests
    {
        private static BattleState StateWith(UnitDefinition unit, int level = 1)
        {
            return new BattleState(1, TeamOf(Place(unit, 3, 0, level)), TeamOf(Place(Idle("Foe"), 3, 5)));
        }

        [TestCase(ClassIds.PALADIN)]
        [TestCase(ClassIds.ROGUE)]
        [TestCase(ClassIds.DRUID)]
        [TestCase(ClassIds.WIZARD)]
        [TestCase(ClassIds.CLERIC)]
        [TestCase(ClassIds.RANGER)]
        [TestCase(ClassIds.WARLOCK)]
        [TestCase(ClassIds.BARBARIAN)]
        public void EveryClassHasItsRuleAtLevelOneAndItsUpgradeFromLevelEleven(int classId)
        {
            UnitDefinition unit = ClassUnit("Unit", classId);

            BattleState one = StateWith(unit);
            BattleState ten = StateWith(unit, LEVEL_BELOW_UPGRADE);
            BattleState eleven = StateWith(unit, UPGRADE_LEVEL);

            Assert.That(one.HasClassRule(one.Units[0], classId), Is.True);
            Assert.That(one.HasClassUpgrade(one.Units[0], classId), Is.False);
            Assert.That(ten.HasClassRule(ten.Units[0], classId), Is.True);
            Assert.That(ten.HasClassUpgrade(ten.Units[0], classId), Is.False);
            Assert.That(eleven.HasClassRule(eleven.Units[0], classId), Is.True);
            Assert.That(eleven.HasClassUpgrade(eleven.Units[0], classId), Is.True);
        }

        [Test]
        public void ARuleBelongsToTheUnitsOwnClassOnly()
        {
            BattleState state = StateWith(ClassUnit("Knight", ClassIds.PALADIN), UPGRADE_LEVEL);

            Assert.That(state.HasClassRule(state.Units[0], ClassIds.ROGUE), Is.False);
            Assert.That(state.HasClassUpgrade(state.Units[0], ClassIds.ROGUE), Is.False);
            Assert.That(state.HasClassRule(state.Units[1], ClassIds.PALADIN), Is.False, "the foe has no class");
        }

        [Test]
        public void ATeamBUnitHasItsRuleToo()
        {
            var state = new BattleState(1, TeamOf(Place(Idle("Foe"), 3, 0)), TeamOf(Place(ClassUnit("Knight", ClassIds.PALADIN), 3, 5, UPGRADE_LEVEL)));

            Assert.That(state.HasClassRule(state.Units[1], ClassIds.PALADIN), Is.True);
            Assert.That(state.HasClassUpgrade(state.Units[1], ClassIds.PALADIN), Is.True);
        }

        [Test]
        public void ADominatedUnitKeepsItsClassRuleAndUpgrade()
        {
            var state = new BattleState(1, TeamOf(Place(Idle("Foe"), 3, 0)), TeamOf(Place(ClassUnit("Knight", ClassIds.PALADIN), 3, 5, UPGRADE_LEVEL)));
            BattleUnit knight = state.Units[1];

            knight.SwitchSide(Team.TeamA, 100);

            Assert.That(knight.IsDominated, Is.True);
            Assert.That(state.HasClassRule(knight, ClassIds.PALADIN), Is.True);
            Assert.That(state.HasClassUpgrade(knight, ClassIds.PALADIN), Is.True);
        }

        private static BattleState StateWithAscended(int ownClass, int ascendedClass, int level)
        {
            var placement = new UnitPlacement(ClassUnit("Unit", ownClass), level, new Cell(3, 0), ascendedClass: ascendedClass);
            return new BattleState(1, TeamOf(placement), TeamOf(Place(Idle("Foe"), 3, 5)));
        }

        [TestCase(ClassIds.PALADIN)]
        [TestCase(ClassIds.ROGUE)]
        [TestCase(ClassIds.DRUID)]
        [TestCase(ClassIds.WIZARD)]
        [TestCase(ClassIds.CLERIC)]
        [TestCase(ClassIds.RANGER)]
        [TestCase(ClassIds.WARLOCK)]
        [TestCase(ClassIds.BARBARIAN)]
        public void AnAscendedUnitHasTheOtherClasssBaseRuleAndNeverItsUpgrade(int ascendedClass)
        {
            int ownClass = ascendedClass == ClassIds.PALADIN ? ClassIds.ROGUE : ClassIds.PALADIN;
            BattleState state = StateWithAscended(ownClass, ascendedClass, SimulationRules.MAX_RANK);
            BattleUnit unit = state.Units[0];

            Assert.That(state.HasClassRule(unit, ascendedClass), Is.True);
            Assert.That(state.HasClassUpgrade(unit, ascendedClass), Is.False);
            Assert.That(state.HasClassRule(unit, ownClass), Is.True);
            Assert.That(state.HasClassUpgrade(unit, ownClass), Is.True, "its own upgrade stays");
        }

        [Test]
        public void AUnitAscendedIntoDruidLeavesAThornbushWithoutThorns()
        {
            BattleState state = StateWithAscended(ClassIds.PALADIN, ClassIds.DRUID, SimulationRules.MAX_RANK);
            BattleUnit unit = state.Units[0];
            unit.Hp = 0;
            unit.MarkDead();
            state.Grid.Remove(unit);

            DruidThornbush.OnFallen(state, unit);

            BattleUnit thornbush = state.Units[state.Units.Count - 1];
            Assert.That(thornbush.IsBlocker, Is.True);
            Assert.That(thornbush.Definition.Passive, Is.EqualTo(UnitPassive.None));
            Assert.That(state.HasClassRule(thornbush, ClassIds.DRUID), Is.False, "a grown unit has no class rule");
        }

        [Test]
        public void AUnitGrownByAnAscendedUnitHasNoClassRule()
        {
            BattleState state = StateWithAscended(ClassIds.DRUID, ClassIds.ROGUE, UPGRADE_LEVEL);

            BattleUnit treant = state.AddSummoned(state.Units[0], RosterUnits.Treant(), new Cell(3, 1));

            Assert.That(state.HasClassRule(treant, ClassIds.ROGUE), Is.False);
        }

        [TestCase(0, false)]
        [TestCase(60, true)]
        public void TheWizardRuleWorksOnAUnitWithAManaBar(int maxMana, bool works)
        {
            Assert.That(ClassRuleFit.Works(ClassUnit("Unit", ClassIds.PALADIN, maxMana: maxMana), ClassIds.WIZARD), Is.EqualTo(works));
        }

        [TestCase(1, false)]
        [TestCase(2, true)]
        public void TheRangerRuleWorksOnAUnitThatReachesPastItsNeighbours(int range, bool works)
        {
            Assert.That(ClassRuleFit.Works(ClassUnit("Unit", ClassIds.PALADIN, attackRange: range), ClassIds.RANGER), Is.EqualTo(works));
        }

        [TestCase(AbilityTargeting.CurrentTarget, true)]
        [TestCase(AbilityTargeting.EnemyBackline, true)]
        [TestCase(AbilityTargeting.Self, false)]
        [TestCase(AbilityTargeting.MostHurtAlly, false)]
        [TestCase(AbilityTargeting.SelfAndAdjacentAllies, false)]
        public void TheWarlockRuleWorksOnAMoveCastOnAnEnemy(AbilityTargeting targeting, bool works)
        {
            AbilityEffect effect = AbilityDefinition.TargetsAllies(targeting) || targeting == AbilityTargeting.Self
                ? AbilityEffect.Shield(10)
                : AbilityEffect.Damage(DamageType.Magic, 10);
            UnitDefinition unit = ClassUnit("Unit", ClassIds.PALADIN, ability: new AbilityDefinition("Move", targeting, effect));

            Assert.That(ClassRuleFit.Works(unit, ClassIds.WARLOCK), Is.EqualTo(works));
        }

        [Test]
        public void TheClericRuleWorksOnAHealingMoveOnlyAndTheWarlockRuleNeedsAMove()
        {
            var heal = new AbilityDefinition("Heal", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(10));

            Assert.That(ClassRuleFit.Works(ClassUnit("Healer", ClassIds.PALADIN, ability: heal), ClassIds.CLERIC), Is.True);
            Assert.That(ClassRuleFit.Works(ClassUnit("Plain", ClassIds.PALADIN), ClassIds.CLERIC), Is.False);
            Assert.That(ClassRuleFit.Works(ClassUnit("Plain", ClassIds.PALADIN), ClassIds.WARLOCK), Is.False);
        }

        [TestCase(ClassIds.PALADIN)]
        [TestCase(ClassIds.ROGUE)]
        [TestCase(ClassIds.DRUID)]
        [TestCase(ClassIds.BARBARIAN)]
        public void TheOtherRulesWorkOnEveryUnit(int classId)
        {
            Assert.That(ClassRuleFit.Works(ClassUnit("Plain", ClassIds.CLERIC, attackRange: 1, maxMana: 0), classId), Is.True);
        }

        [Test]
        public void AUnitGrownInTheFightHasNoClassRuleEvenWithAClassOfItsOwn()
        {
            BattleState state = StateWith(ClassUnit("Keeper", ClassIds.DRUID), UPGRADE_LEVEL);
            BattleUnit keeper = state.Units[0];

            BattleUnit treant = state.AddSummoned(keeper, RosterUnits.Treant(), new Cell(3, 1));

            Assert.That(treant.Definition.ClassId, Is.EqualTo(ClassIds.DRUID));
            Assert.That(state.HasClassRule(treant, ClassIds.DRUID), Is.False);
            Assert.That(state.HasClassUpgrade(treant, ClassIds.DRUID), Is.False);
            Assert.That(state.HasClassRule(keeper, ClassIds.DRUID), Is.True);
        }
    }
}
