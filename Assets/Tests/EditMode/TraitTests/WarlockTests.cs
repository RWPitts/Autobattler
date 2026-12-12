using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;
using static Autobattler.Simulation.Tests.TraitUnits;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Warlock: a Warlock's cast Curses its target, which takes more damage; from level 11 a Cursed unit that falls passes it on.</summary>
    public class WarlockTests
    {
        private const int HEXER = 0;
        private const int DAMAGE = 100;

        private static readonly AbilityDefinition POKE = new AbilityDefinition("Poke", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));

        /// <summary>Attacks at ticks 10, 50, ... and casts on its target at ticks 30, 70, ...</summary>
        private static UnitDefinition Hexer(int damage, int classId = ClassIds.WARLOCK)
        {
            return ClassUnit("Hexer", classId, damage: damage, ability: POKE, maxMana: 10);
        }

        private static BattleResult HexerFights(int classId = ClassIds.WARLOCK)
        {
            return Fight(TeamOf(Place(Hexer(DAMAGE, classId), 3, 2)), TeamOf(Place(Idle("Foe"), 3, 3)));
        }

        private static BattleEvent FirstCurse(BattleResult result, int unitId)
        {
            return EventsOf(result, BattleEventType.StatusApplied, unitId).FirstOrDefault(e => e.Status == StatusKind.Curse);
        }

        [Test]
        public void AWarlockCursesTheCastTargetSoHitsDealMore()
        {
            BattleResult result = HexerFights();
            int foe = 1;
            BattleEvent cast = EventsOf(result, BattleEventType.Cast, HEXER).First();

            BattleEvent curse = FirstCurse(result, foe);
            var attacks = EventsOf(result, BattleEventType.Damaged, foe).Where(e => e.OtherUnitId == HEXER && e.DamageType == DamageType.Physical).ToList();

            Assert.That(curse.Tick, Is.EqualTo(cast.Tick));
            Assert.That(curse.Amount, Is.EqualTo(TraitRules.WARLOCK_CURSE_TICKS));
            Assert.That(curse.OtherUnitId, Is.EqualTo(HEXER));
            Assert.That(attacks.First().Amount, Is.EqualTo(DAMAGE), "before the curse");
            Assert.That(attacks.First(e => e.Tick > cast.Tick).Amount, Is.EqualTo(DAMAGE * (100 + TraitRules.CURSE_DAMAGE_PERCENT) / 100));
        }

        [Test]
        public void AnEnemyTeamWarlockCursesTheCastTarget()
        {
            BattleResult result = Fight(TeamOf(Place(Idle("Foe"), 3, 2)), TeamOf(Place(Hexer(DAMAGE), 3, 3)));

            BattleEvent curse = FirstCurse(result, 0);

            Assert.That(curse, Is.Not.Null);
            Assert.That(curse.OtherUnitId, Is.EqualTo(1));
        }

        [Test]
        public void AUnitOfAnotherClassCursesNobody()
        {
            BattleResult result = HexerFights(UnitDefinition.NO_CLASS);
            int foe = 1;
            BattleEvent cast = EventsOf(result, BattleEventType.Cast, HEXER).First();

            Assert.That(EventsOf(result, BattleEventType.StatusApplied).Where(e => e.Status == StatusKind.Curse), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Damaged, foe).First(e => e.OtherUnitId == HEXER && e.DamageType == DamageType.Physical && e.Tick > cast.Tick).Amount,
                Is.EqualTo(DAMAGE));
        }

        /// <summary>
        /// The Hexer (id 0) curses the victim at tick 30; a killer (id 1) next to it one-shots the victim (id 2) at tick 40. Of the victim's
        /// allies, the near one (id 3) stands next to it and the far one (id 4) 3 cells away.
        /// </summary>
        private static BattleResult CursedVictimFalls(int level)
        {
            TeamSetup teamA = TeamOf(Place(Hexer(1), 3, 2, level), Place(Unit("Killer", UnitOrigin.None, damage: 1000, attackInterval: 80), 2, 2));
            TeamSetup teamB = TeamOf(Place(Idle("Victim", maxHp: 500), 3, 3), Place(Idle("Near"), 4, 4), Place(Idle("Far"), 0, 5));
            return Fight(teamA, teamB);
        }

        [Test]
        public void ALevelElevenWarlockPassesTheCurseOfAFallenUnitToItsNearestAlly()
        {
            BattleResult result = CursedVictimFalls(UPGRADE_LEVEL);
            int victim = 2;

            int died = EventsOf(result, BattleEventType.Died, victim).Single().Tick;
            BattleEvent passed = FirstCurse(result, victim + 1);

            Assert.That(FirstCurse(result, victim).Tick, Is.LessThan(died));
            Assert.That(passed.Tick, Is.EqualTo(died + 1));
            Assert.That(passed.OtherUnitId, Is.EqualTo(HEXER), "the same curser");
            Assert.That(passed.Amount, Is.EqualTo(TraitRules.WARLOCK_CURSE_TICKS));
            Assert.That(EventsOf(result, BattleEventType.StatusApplied, victim + 2).Where(e => e.Tick == died + 1), Is.Empty);
        }

        [Test]
        public void ALevelTenWarlockLetsTheCurseFallWithTheUnit()
        {
            BattleResult result = CursedVictimFalls(LEVEL_BELOW_UPGRADE);
            int victim = 2;

            int died = EventsOf(result, BattleEventType.Died, victim).Single().Tick;

            Assert.That(FirstCurse(result, victim).Tick, Is.LessThan(died));
            Assert.That(EventsOf(result, BattleEventType.StatusApplied, victim + 1).Where(e => e.Tick == died + 1), Is.Empty);
        }
    }
}
