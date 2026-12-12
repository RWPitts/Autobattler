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
