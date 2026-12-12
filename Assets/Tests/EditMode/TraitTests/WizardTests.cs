using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Wizard: every Wizard starts the fight with mana; from level 11 each cast gives the nearest ally with a mana bar mana.</summary>
    public class WizardTests
    {
        private const int SPARK = 0;

        private static readonly AbilityDefinition POKE = new AbilityDefinition("Poke", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));

        /// <summary>Its starting mana fills its bar, so it casts at its first action (tick 10).</summary>
        private static UnitDefinition Spark()
        {
            return ClassUnit("Spark", ClassIds.WIZARD, ability: POKE, maxMana: 10);
        }

        /// <summary>Never attacks and isn't hit, so only the Wizard rules change its mana; its big bar never fills.</summary>
        private static UnitDefinition Sage()
        {
            return ClassUnit("Sage", ClassIds.WIZARD, ability: POKE, maxMana: 1000, attackInterval: IDLE_INTERVAL);
        }

        /// <summary>An ally of another class with a big mana bar that never attacks.</summary>
        private static UnitDefinition Priest(string name)
        {
            return ClassUnit(name, ClassIds.CLERIC, ability: POKE, maxMana: 1000, attackInterval: IDLE_INTERVAL);
        }

        /// <summary>An ally without an ability, so without a mana bar.</summary>
        private static UnitDefinition Brawler(string name)
        {
            return ClassUnit(name, UnitDefinition.NO_CLASS, attackInterval: IDLE_INTERVAL);
        }

        private static BattleResult FightWith(TeamSetup teamA)
        {
            return Fight(teamA, TeamOf(Place(Idle("Foe"), 3, 5)));
        }

        [Test]
        public void AWizardAloneStartsTheFightWithMana()
        {
            BattleResult result = FightWith(TeamOf(Place(Sage(), 3, 1)));

            BattleEvent mana = EventsOf(result, BattleEventType.ManaChanged, 0).Single();

            Assert.That(mana.Tick, Is.EqualTo(0));
            Assert.That(mana.Amount, Is.EqualTo(TraitRules.WIZARD_START_MANA));
        }

        [Test]
        public void TwoWizardsEachStartWithMana()
        {
            BattleResult result = FightWith(TeamOf(Place(Sage(), 3, 1), Place(Sage(), 4, 1)));

            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 0).Select(e => e.Amount), Is.EqualTo(new[] { TraitRules.WIZARD_START_MANA }));
            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 1).Select(e => e.Amount), Is.EqualTo(new[] { TraitRules.WIZARD_START_MANA }));
        }

        [Test]
        public void AnEnemyTeamWizardStartsWithMana()
        {
            BattleResult result = Fight(TeamOf(Place(Idle("Foe"), 3, 0)), TeamOf(Place(Sage(), 3, 4)));

            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 1).Single().Amount, Is.EqualTo(TraitRules.WIZARD_START_MANA));
        }

        [Test]
        public void AUnitOfAnotherClassStartsWithoutMana()
        {
            BattleResult result = FightWith(TeamOf(Place(Priest("Priest"), 3, 1)));

            Assert.That(EventsOf(result, BattleEventType.ManaChanged), Is.Empty);
        }

        /// <summary>The Spark (id 0) casts at tick 10 and then keeps casting; the allies never act.</summary>
        private static BattleResult SparkCasts(int level, params UnitPlacement[] allies)
        {
            return FightWith(new TeamSetup(new[] { Place(Spark(), 3, 1, level) }.Concat(allies)));
        }

        [Test]
        public void ALevelElevenWizardGivesTheNearestAllyWithAManaBarManaWhenItCasts()
        {
            // The Brawler is nearer but has no mana bar, so the Priest (id 2), a Cleric, gets it.
            BattleResult result = SparkCasts(UPGRADE_LEVEL, Place(Brawler("Brawler"), 3, 2), Place(Priest("Priest"), 5, 1));
            BattleEvent cast = EventsOf(result, BattleEventType.Cast, SPARK).First();

            BattleEvent mana = EventsOf(result, BattleEventType.ManaChanged, 2).First();

            Assert.That(mana.Tick, Is.EqualTo(cast.Tick));
            Assert.That(mana.Amount, Is.EqualTo(TraitRules.WIZARD_SHARE_MANA));
            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 1), Is.Empty);
        }

        [Test]
        public void ALevelElevenWizardsNearestTieGoesToTheLowestId()
        {
            BattleResult result = SparkCasts(UPGRADE_LEVEL, Place(Priest("Left"), 2, 1), Place(Priest("Right"), 4, 1));

            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 1).First().Amount, Is.EqualTo(TraitRules.WIZARD_SHARE_MANA));
            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 2), Is.Empty);
        }

        [Test]
        public void ALevelElevenWizardWithNoAllyWithAManaBarGivesNothing()
        {
            BattleResult result = SparkCasts(UPGRADE_LEVEL, Place(Brawler("Brawler"), 3, 2));

            Assert.That(EventsOf(result, BattleEventType.Cast, SPARK), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 1), Is.Empty);
        }

        [Test]
        public void ALevelTenWizardGivesNoMana()
        {
            BattleResult result = SparkCasts(LEVEL_BELOW_UPGRADE, Place(Priest("Priest"), 5, 1));

            Assert.That(EventsOf(result, BattleEventType.Cast, SPARK), Is.Not.Empty);
            Assert.That(EventsOf(result, BattleEventType.ManaChanged, 1), Is.Empty);
        }
    }
}
