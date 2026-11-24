using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    public class ClassCounterTests
    {
        // Paladin, Ranger, Druid, Cleric, Warlock, Barbarian, Rogue, Wizard, and back to the Paladin.
        private static readonly UnitClass[] WHEEL =
        {
            UnitClass.Paladin, UnitClass.Ranger, UnitClass.Druid, UnitClass.Cleric,
            UnitClass.Warlock, UnitClass.Barbarian, UnitClass.Rogue, UnitClass.Wizard,
        };

        private static readonly UnitClass[] ALL_CLASSES = Enumerable.Range(0, RunRules.CLASS_COUNT).Select(i => (UnitClass)i).ToArray();

        [Test]
        public void EveryClassIsStrongVsTheNextOneAroundTheWheel()
        {
            for (int i = 0; i < WHEEL.Length; i++)
            {
                Assert.That(ClassCounters.StrongVs(WHEEL[i]), Is.EqualTo(WHEEL[(i + 1) % WHEEL.Length]), WHEEL[i].ToString());
            }
        }

        [Test]
        public void EveryClassIsWeakVsThePreviousOneAroundTheWheel()
        {
            for (int i = 0; i < WHEEL.Length; i++)
            {
                Assert.That(ClassCounters.WeakVs(WHEEL[i]), Is.EqualTo(WHEEL[(i + WHEEL.Length - 1) % WHEEL.Length]), WHEEL[i].ToString());
            }
        }

        [Test]
        public void TheWheelHoldsEveryClassExactlyOnce()
        {
            Assert.That(WHEEL.Distinct().Count(), Is.EqualTo(RunRules.CLASS_COUNT));
            Assert.That(WHEEL, Is.EquivalentTo(ALL_CLASSES));
        }

        [Test]
        public void ThePaladinBeatsTheRangerAndTheWizardBeatsThePaladin()
        {
            Assert.That(ClassCounters.StrongVs(UnitClass.Paladin), Is.EqualTo(UnitClass.Ranger));
            Assert.That(ClassCounters.WeakVs(UnitClass.Paladin), Is.EqualTo(UnitClass.Wizard));
            Assert.That(ClassCounters.StrongVs(UnitClass.Wizard), Is.EqualTo(UnitClass.Paladin));
        }

        [Test]
        public void TheStrongClassDealsTwelveHundredthsAndTakesEightHundredths()
        {
            foreach (UnitClass unitClass in ALL_CLASSES)
            {
                UnitClass victim = ClassCounters.StrongVs(unitClass);
                Assert.That(ClassCounters.Permille(unitClass, victim), Is.EqualTo(1200), unitClass + " vs " + victim);
                Assert.That(ClassCounters.Permille(victim, unitClass), Is.EqualTo(800), victim + " vs " + unitClass);
            }
        }

        [Test]
        public void EveryOtherPairIsNeutral()
        {
            foreach (UnitClass attacker in ALL_CLASSES)
            {
                foreach (UnitClass defender in ALL_CLASSES)
                {
                    bool isCounter = ClassCounters.StrongVs(attacker) == defender || ClassCounters.WeakVs(attacker) == defender;
                    if (!isCounter)
                    {
                        Assert.That(ClassCounters.Permille(attacker, defender), Is.EqualTo(1000), attacker + " vs " + defender);
                    }
                }
            }
        }

        [Test]
        public void WithTheWheelOffFightsDealNormalDamageForEveryPair()
        {
            Assert.That(ClassCounters.IsOn, Is.False);
            CounterTable table = ClassCounters.ForFights();
            for (int attacker = 0; attacker <= (int)UnitClass.Monster; attacker++)
            {
                for (int defender = 0; defender <= (int)UnitClass.Monster; defender++)
                {
                    Assert.That(table.GetPermille(attacker, defender), Is.EqualTo(1000), attacker + " vs " + defender);
                }
            }
        }

        [Test]
        public void WithTheWheelOffNoClassHasCountersAndTheMonsterNeverDoes()
        {
            Assert.That(ClassCounters.HasCounters(UnitClass.Monster), Is.False);
            foreach (UnitClass unitClass in ALL_CLASSES)
            {
                Assert.That(ClassCounters.HasCounters(unitClass), Is.False, unitClass.ToString());
            }
        }

        [Test]
        public void TheSimulationTableAgreesWithTheWheelForEveryPair()
        {
            CounterTable table = ClassCounters.BuildTable();

            foreach (UnitClass attacker in ALL_CLASSES)
            {
                foreach (UnitClass defender in ALL_CLASSES)
                {
                    Assert.That(table.GetPermille((int)attacker, (int)defender), Is.EqualTo(ClassCounters.Permille(attacker, defender)), attacker + " vs " + defender);
                }
            }
        }

        [Test]
        public void AFightWithTheWheelDealsExtraDamageToTheCounteredClassAndLessBack()
        {
            BattleResult result = Duel(UnitClass.Paladin, UnitClass.Ranger);

            Assert.That(FirstHitOn(result, victimId: 1), Is.EqualTo(120), "the Paladin is strong vs the Ranger");
            Assert.That(FirstHitOn(result, victimId: 0), Is.EqualTo(80), "the Ranger is weak vs the Paladin");
        }

        [Test]
        public void AFightBetweenUnrelatedClassesDealsNormalDamage()
        {
            BattleResult result = Duel(UnitClass.Paladin, UnitClass.Rogue);

            Assert.That(FirstHitOn(result, victimId: 1), Is.EqualTo(100));
            Assert.That(FirstHitOn(result, victimId: 0), Is.EqualTo(100));
        }

        [Test]
        public void TheCounterIsOneWayAroundTheWheel()
        {
            BattleResult result = Duel(UnitClass.Wizard, UnitClass.Paladin);

            Assert.That(FirstHitOn(result, victimId: 1), Is.EqualTo(120), "the Wizard is strong vs the Paladin");
            Assert.That(FirstHitOn(result, victimId: 0), Is.EqualTo(80));
        }

        [Test]
        public void AFightWithTheWheelPlaysOutTheSameEveryTime()
        {
            BattleResult first = Duel(UnitClass.Cleric, UnitClass.Warlock);
            BattleResult second = Duel(UnitClass.Cleric, UnitClass.Warlock);

            Assert.That(second.Events.Count, Is.EqualTo(first.Events.Count));
            for (int i = 0; i < first.Events.Count; i++)
            {
                Assert.That(second.Events[i].Amount, Is.EqualTo(first.Events[i].Amount), "event " + i);
                Assert.That(second.Events[i].Tick, Is.EqualTo(first.Events[i].Tick), "event " + i);
            }
        }

        /// <summary>Two melee units side by side across the midline, each with huge HP and 100 damage, so only the counters change a hit.</summary>
        private static BattleResult Duel(UnitClass attackerClass, UnitClass defenderClass)
        {
            var teamA = new TeamSetup(new[] { new UnitPlacement(Fighter(attackerClass), 1, new Cell(3, 2)) });
            var teamB = new TeamSetup(new[] { new UnitPlacement(Fighter(defenderClass), 1, new Cell(3, 3)) });
            return BattleEngine.Simulate(1, teamA, teamB, ClassCounters.BuildTable());
        }

        private static UnitDefinition Fighter(UnitClass unitClass)
        {
            return new UnitDefinition(unitClass.ToString(), maxHp: 1000000, attackDamage: 100, classId: (int)unitClass);
        }

        private static int FirstHitOn(BattleResult result, int victimId)
        {
            return result.Events.First(e => e.Type == BattleEventType.Damaged && e.UnitId == victimId).Amount;
        }
    }
}
