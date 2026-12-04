using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ProtectionUnits;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Poison: every enemy within radius 1 of the target is poisoned for 80 ticks and takes magic damage in 4 pulses, one every 20
    /// ticks, cut by magic resist. A new poison replaces the old one (it never stacks). A poisoned unit receives half healing, but
    /// not half shields. A pulse is not a hit: no Guard, no Thorns, no mana, no crit and no Backstab, and a shield absorbs it.
    /// </summary>
    public class PoisonTests
    {
        private const int POISONER = 0;
        private const int PER_PULSE = 40;

        // A poisoner that casts once in the fight: its first attack is on tick 100 and its first cast on tick 300, so the pulses are on 320, 340, 360 and 380.
        private const int SLOW_CAST = 300;

        private static UnitDefinition SlowPoisoner(int perPulse = PER_PULSE)
        {
            return Caster(Blight(perPulse), attackInterval: 200);
        }

        private static List<BattleEvent> Pulses(BattleResult result, int victim)
        {
            return EventsOf(result, BattleEventType.Damaged, victim).Where(e => e.IsPoison).ToList();
        }

        private static BattleResult PoisonedStatues(UnitDefinition poisoner, int rank = 1, int magicResist = 0)
        {
            TeamSetup teamA = TeamOf(Place(poisoner, 3, 0, rank));
            TeamSetup teamB = TeamOf(Place(Statue(magicResist: magicResist), 3, 3), Place(Statue(magicResist: magicResist), 4, 4), Place(Statue(magicResist: magicResist), 3, 5));
            return Fight(teamA, teamB);
        }

        [Test]
        public void PoisonReachesTheTargetAndTheEnemiesWithinRadiusOneOnly()
        {
            BattleResult result = PoisonedStatues(SlowPoisoner());

            var applied = EventsOf(result, BattleEventType.PoisonApplied).Where(e => e.Tick == SLOW_CAST).ToList();

            Assert.That(EventsOf(result, BattleEventType.Cast, POISONER).First().Tick, Is.EqualTo(SLOW_CAST));
            Assert.That(applied.Select(e => e.UnitId), Is.EqualTo(new[] { 1, 2 }), "(3, 3) and its diagonal neighbour (4, 4); not (3, 5), two cells away");
            Assert.That(applied.All(e => e.OtherUnitId == POISONER && e.Amount == SimulationRules.POISON_TICKS), Is.True);
        }

        [Test]
        public void ThePoisonPulsesFourTimesTwentyTicksApartThenEnds()
        {
            BattleResult result = PoisonedStatues(SlowPoisoner());

            var pulses = Pulses(result, 1).Take(4).ToList();
            BattleEvent ended = EventsOf(result, BattleEventType.PoisonEnded, 1).First();

            Assert.That(pulses.Select(e => e.Tick), Is.EqualTo(new[] { 320, 340, 360, 380 }));
            Assert.That(pulses.All(e => e.Amount == PER_PULSE && e.OtherUnitId == POISONER && e.DamageType == DamageType.Magic), Is.True);
            Assert.That(ended.Tick, Is.EqualTo(380), "it ends on the tick of its last pulse");
            Assert.That(Pulses(result, 1).Count(e => e.Tick < 700), Is.EqualTo(4), "no fifth pulse");
            Assert.That(Pulses(result, 3), Is.Empty, "the statue two cells away is not poisoned");
        }

        [Test]
        public void EachPulseIsCutByMagicResist()
        {
            BattleResult result = PoisonedStatues(SlowPoisoner(), magicResist: 100);

            Assert.That(Pulses(result, 1).All(e => e.Amount == PER_PULSE / 2), Is.True, "100 magic resist halves 40");
        }

        [Test]
        public void ThePulseScalesWithTheRankOfThePoisoner()
        {
            BattleResult result = PoisonedStatues(SlowPoisoner(), rank: 3);

            Assert.That(Pulses(result, 1).All(e => e.Amount == SimulationRules.ScaleByRank(PER_PULSE, 3)), Is.True);
        }

        [Test]
        public void ARecastRefreshesThePoisonInsteadOfStackingIt()
        {
            // This poisoner casts every 40 ticks (30, 70, 110 and so on): the pulses stay one every 20 ticks, never two at once.
            BattleResult result = PoisonedStatues(Caster(Blight(PER_PULSE)));

            var pulses = Pulses(result, 1);

            Assert.That(pulses.Count, Is.GreaterThan(20));
            Assert.That(pulses.Select(e => e.Tick).Take(8), Is.EqualTo(new[] { 50, 70, 90, 110, 130, 150, 170, 190 }));
            Assert.That(pulses.Select(e => e.Tick).Distinct().Count(), Is.EqualTo(pulses.Count), "never two pulses on one tick");
            Assert.That(pulses.All(e => e.Amount == PER_PULSE), Is.True);
        }

        [Test]
        public void ANewPoisonReplacesTheStrengthAndTheSourceOfTheOldOne()
        {
            // The weak poisoner casts on ticks 70, 150, 230; the strong one on 90, 190: each cast replaces the poison there is.
            var weak = Caster(Blight(20), maxMana: 30);
            var strong = Caster(Blight(60), maxMana: 40);
            TeamSetup teamA = TeamOf(Place(weak, 3, 0), Place(strong, 4, 0));
            TeamSetup teamB = TeamOf(Place(Statue(), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            var casts = EventsOf(result, BattleEventType.Cast).Take(4).Select(e => (e.Tick, e.UnitId)).ToList();
            var pulses = Pulses(result, 2).Take(7).Select(e => (e.Tick, e.OtherUnitId, e.Amount)).ToList();

            Assert.That(casts, Is.EqualTo(new[] { (70, 0), (90, 1), (150, 0), (190, 1) }));
            Assert.That(pulses, Is.EqualTo(new[] { (90, 0, 20), (110, 1, 60), (130, 1, 60), (150, 1, 60), (170, 0, 20), (190, 0, 20), (210, 1, 60) }));
        }

        [Test]
        public void AUnitWhoseHpDropsToZeroFromPoisonDiesAndItsPoisonEndsWithNoEvent()
        {
            TeamSetup teamA = TeamOf(Place(SlowPoisoner(), 3, 0));
            TeamSetup teamB = TeamOf(Place(Statue(maxHp: 100), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            BattleEvent died = EventsOf(result, BattleEventType.Died, 1).Single();
            Assert.That(Pulses(result, 1).Last().Tick, Is.EqualTo(died.Tick));
            Assert.That(EventsOf(result, BattleEventType.PoisonEnded, 1), Is.Empty);
            Assert.That(EventsOf(result, BattleEventType.Damaged, 1).Where(e => e.Tick > died.Tick), Is.Empty);
        }

        [Test]
        public void PoisonDamageCountsForThePoisonerInTheRecap()
        {
            BattleResult result = PoisonedStatues(SlowPoisoner());

            UnitRecap recap = FightRecap.Build(result).TeamA.Single(u => u.Id == POISONER);
            int fromEvents = EventsOf(result, BattleEventType.Damaged).Where(e => e.OtherUnitId == POISONER).Sum(e => e.Amount);

            Assert.That(recap.DamageDealt, Is.EqualTo(fromEvents));
            Assert.That(recap.DamageDealt, Is.GreaterThanOrEqualTo(2 * 4 * PER_PULSE), "two victims, four pulses each");
        }

        // Half healing -------------------------------------------------------------------------------------------------

        [Test]
        public void APoisonedUnitReceivesHalfHealing()
        {
            // A statue started at half HP (500 of 1000) is healed 200 on ticks 30, 70 and so on. The poison starts at the end of tick 30, so only the first heal is whole.
            var wounded = new UnitPlacement(Statue(maxHp: 1000), 1, new Cell(3, 3)).StartingAtHalfHp();
            TeamSetup teamA = TeamOf(Place(Caster(Blight(PER_PULSE)), 3, 0));
            TeamSetup teamB = TeamOf(wounded, Place(Mender(heal: 200), 6, 5));

            BattleResult result = Fight(teamA, teamB);

            var heals = EventsOf(result, BattleEventType.Healed, 1).Take(3).Select(e => (e.Tick, e.Amount)).ToList();
            Assert.That(heals, Is.EqualTo(new[] { (30, 200), (70, 100), (110, 100) }));
        }

        [Test]
        public void ADeathWardHealsHalfOnAPoisonedUnit()
        {
            // The ward would heal 100; the unit is poisoned when the big hit lands on tick 100, so it heals 50.
            var wardStatue = Statue(maxHp: 1000, passive: UnitPassive.DeathWard, passiveAmount: 100);
            var bigHitter = new UnitDefinition("Big", TestUnits.BIG_HP, 5000, attackRange: 6, attackInterval: 200, critEvery: 0);
            TeamSetup teamA = TeamOf(Place(Caster(Blight(PER_PULSE)), 3, 0), Place(bigHitter, 4, 0));
            TeamSetup teamB = TeamOf(Place(wardStatue, 3, 3));

            BattleResult result = Fight(teamA, teamB);

            BattleEvent saved = EventsOf(result, BattleEventType.Saved, 2).First();
            Assert.That(saved.Tick, Is.EqualTo(100));
            Assert.That(saved.Amount, Is.EqualTo(50));
        }

        [Test]
        public void ARagingUnitHealsHalfAsMuchFromItsAttacksWhilePoisoned()
        {
            // The Berserker starts at half HP, 50 of 100 and rages below half, healing 25% of its 20 damage (5). While poisoned it heals 2.
            var berserker = new UnitPlacement(Berserker(), 1, new Cell(3, 2)).StartingAtHalfHp();
            TeamSetup teamA = TeamOf(berserker);
            TeamSetup teamB = TeamOf(Place(Caster(Blight(5)), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            var selfHeals = EventsOf(result, BattleEventType.Healed, 0).Where(e => e.OtherUnitId == 0).ToList();
            var poisonedTicks = new HashSet<int>(EventsOf(result, BattleEventType.PoisonApplied, 0).SelectMany(e => Enumerable.Range(e.Tick + 1, SimulationRules.POISON_TICKS)));

            Assert.That(selfHeals.Where(e => !poisonedTicks.Contains(e.Tick)).All(e => e.Amount == 5), Is.True);
            Assert.That(selfHeals.Where(e => poisonedTicks.Contains(e.Tick)), Is.Not.Empty);
            Assert.That(selfHeals.Where(e => poisonedTicks.Contains(e.Tick)).All(e => e.Amount == 2), Is.True);
        }

        [Test]
        public void ShieldsAreNotHealingSoAPoisonedUnitGetsTheWholeShield()
        {
            // The Warder shields itself for 70 on ticks 30, 70 and so on; it is poisoned from tick 30 on.
            TeamSetup teamA = TeamOf(Place(Caster(Blight(PER_PULSE)), 3, 0));
            TeamSetup teamB = TeamOf(Place(Warder(), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            var shields = EventsOf(result, BattleEventType.ShieldApplied, 1).Take(3).ToList();
            Assert.That(shields.Select(e => e.Tick), Is.EqualTo(new[] { 30, 70, 110 }));
            Assert.That(shields.All(e => e.Amount == SHIELD), Is.True);
        }

        // A pulse is not a hit -----------------------------------------------------------------------------------------

        [Test]
        public void AShieldAbsorbsPulses()
        {
            // The Warder's shield of 70 (tick 30) takes the whole first pulse (tick 50: 40) and what is left of it for the second (tick 70: 40): 70 - 40 - 1,
            // the 1 being the poisoner's own basic attack on tick 50. A new shield follows on tick 70.
            TeamSetup teamA = TeamOf(Place(Caster(Blight(PER_PULSE)), 3, 0));
            TeamSetup teamB = TeamOf(Place(Warder(), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            var pulses = Pulses(result, 1).Take(2).ToList();
            Assert.That(pulses.Select(e => (e.Tick, e.Amount, e.Absorbed)), Is.EqualTo(new[] { (50, PER_PULSE, PER_PULSE), (70, PER_PULSE, SHIELD - PER_PULSE - 1) }));
        }

        [Test]
        public void AGuardDoesNotTakeHalfOfAPulse()
        {
            // The Guard at (3, 3) is the target; the statue behind it at (3, 4) is within radius 1 and so poisoned, and its pulses are whole.
            TeamSetup teamA = TeamOf(Place(SlowPoisoner(), 3, 0));
            TeamSetup teamB = TeamOf(Place(Statue(passive: UnitPassive.Guard), 3, 3), Place(Statue(), 3, 4));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(Pulses(result, 2), Is.Not.Empty);
            Assert.That(Pulses(result, 2).All(e => e.Amount == PER_PULSE), Is.True);
            Assert.That(EventsOf(result, BattleEventType.Guarded), Is.Empty);
        }

        [Test]
        public void PulsesDoNotSetOffThorns()
        {
            // A melee poisoner beside a Thorns unit: its basic attacks set thorns off, its poison pulses do not.
            var melee = new UnitDefinition("Melee poisoner", TestUnits.BIG_HP, 1, critEvery: 0, maxMana: 10, ability: Blight(PER_PULSE));
            TeamSetup teamA = TeamOf(Place(melee, 3, 2));
            TeamSetup teamB = TeamOf(Place(Statue(passive: UnitPassive.Thorns, passiveAmount: 12), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            int basicAttacks = EventsOf(result, BattleEventType.Attacked, POISONER).Count;
            int thorns = EventsOf(result, BattleEventType.Damaged, POISONER).Count(e => e.IsThorns);

            Assert.That(Pulses(result, 1), Is.Not.Empty);
            Assert.That(thorns, Is.EqualTo(basicAttacks));
        }

        [Test]
        public void PulsesGiveTheVictimNoMana()
        {
            TeamSetup teamA = TeamOf(Place(Caster(Blight(PER_PULSE)), 3, 0));
            TeamSetup teamB = TeamOf(Place(Statue(maxMana: 1000, ability: Hex()), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            int hits = EventsOf(result, BattleEventType.Damaged, 1).Count(e => !e.IsPoison);
            Assert.That(Pulses(result, 1).Count, Is.GreaterThan(10));
            Assert.That(result.Units[1].Mana, Is.EqualTo(hits * SimulationRules.MANA_PER_HIT), "only the poisoner's basic attacks fed it");
        }

        [Test]
        public void PulsesNeitherCritNorBackstab()
        {
            // This poisoner crits on every basic attack and has Backstab; its pulses are whole all the same.
            var poisoner = Caster(Blight(PER_PULSE), passive: UnitPassive.Backstab, critEvery: 1);
            TeamSetup teamA = TeamOf(Place(poisoner, 3, 0));
            TeamSetup teamB = TeamOf(Place(Statue(), 3, 3));

            BattleResult result = Fight(teamA, teamB);

            Assert.That(Pulses(result, 1), Is.Not.Empty);
            Assert.That(Pulses(result, 1).All(e => !e.IsCrit && !e.IsBackstab && e.Amount == PER_PULSE), Is.True);
        }

        [Test]
        public void APoisonFightPlaysOutTheSameEveryTime()
        {
            uint hash = EventHash.Compute(PoisonedStatues(Caster(Blight(PER_PULSE))).Events);

            Assert.That(EventHash.Compute(PoisonedStatues(Caster(Blight(PER_PULSE))).Events), Is.EqualTo(hash));
        }
    }
}
