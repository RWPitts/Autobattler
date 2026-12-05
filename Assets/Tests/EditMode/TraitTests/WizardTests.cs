using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Wizard: Wizards start the fight with mana; (3) each Wizard cast gives the other Wizards mana.</summary>
    public class WizardTests
    {
        private const int SPARK = 0;
        private const int SAGE = 1;

        private static readonly AbilityDefinition POKE = new AbilityDefinition("Poke", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));

        /// <summary>Its starting mana fills its bar, so it casts at its first action (tick 10).</summary>
        private static UnitDefinition Spark()
        {
            return ClassUnit("Spark", ClassIds.WIZARD, ability: POKE, maxMana: 10);
        }

        /// <summary>Never attacks and isn't hit, so only the traits change its mana; its big bar never fills.</summary>
        private static UnitDefinition Sage()
        {
            return ClassUnit("Sage", ClassIds.WIZARD, ability: POKE, maxMana: 1000, attackInterval: IDLE_INTERVAL);
        }

        private static BattleResult FightWith(TeamSetup teamA)
        {
            return Fight(teamA, TeamOf(Place(Idle("Foe"), 3, 5)));
        }

        [Test]
        public void TwoWizardsStartTheFightWithMana()
        {
            BattleResult result = FightWith(ClassTeam(ClassIds.WIZARD, 1, Place(Sage(), 3, 1)));

            BattleEvent mana = EventsOf(result, BattleEventType.ManaChanged, 0).Single();

            Assert.That(mana.Tick, Is.EqualTo(0));
            Assert.That(mana.Amount, Is.EqualTo(TraitRules.WIZARD_START_MANA));
        }

        [Test]
        public void OneWizardStartsWithoutMana()
        {
            BattleResult result = FightWith(TeamOf(Place(Sage(), 3, 1)));

            Assert.That(EventsOf(result, BattleEventType.ManaChanged), Is.Empty);
        }

        [Test]
        public void ThreeWizardsGiveTheOtherWizardsManaWhenOneCasts()
        {
            BattleResult result = FightWith(ClassTeam(ClassIds.WIZARD, 1, Place(Spark(), 3, 1), Place(Sage(), 4, 1)));
            BattleEvent cast = EventsOf(result, BattleEventType.Cast, SPARK).First();

            var sageMana = EventsOf(result, BattleEventType.ManaChanged, SAGE).Take(2).ToList();

            Assert.That(sageMana.Select(e => e.Tick), Is.EqualTo(new[] { 0, cast.Tick }));
            Assert.That(sageMana[1].Amount, Is.EqualTo(TraitRules.WIZARD_START_MANA + TraitRules.WIZARD_SHARE_MANA));
        }

        [Test]
        public void TwoWizardsShareNoMana()
        {
            BattleResult result = FightWith(TeamOf(Place(Spark(), 3, 1), Place(Sage(), 4, 1)));

            Assert.That(EventsOf(result, BattleEventType.Cast, SPARK), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.ManaChanged, SAGE).Select(e => e.Tick), Is.EqualTo(new[] { 0 }));
        }
    }
}
