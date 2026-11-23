using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>The backstab passive: basic attacks deal double damage when the target is attacking some other unit.</summary>
    public class BackstabTests
    {
        private const int STABBER = 0;
        private const int DECOY = 1;
        private const int VICTIM = 2;
        private const int DAMAGE = 40;

        private static UnitDefinition Stabber(UnitPassive passive)
        {
            return new UnitDefinition("Stabber", TestUnits.BIG_HP, DAMAGE, attackRange: 6, critEvery: 0, passive: passive);
        }

        private static UnitDefinition Victim()
        {
            return new UnitDefinition("Victim", TestUnits.BIG_HP, 1, attackRange: 6, critEvery: 0);
        }

        /// <summary>The stabber stands in the back row; the victim shoots the decoy standing in front of it, so it is attacking someone else.</summary>
        private static BattleResult FightWithADecoy(UnitPassive passive)
        {
            TeamSetup teamA = TeamOf(Place(Stabber(passive), 3, 0), Place(TestUnits.Turret(), 3, 2));
            TeamSetup teamB = TeamOf(Place(Victim(), 3, 3));
            return Fight(teamA, teamB);
        }

        private static BattleEvent FirstHitOnTheVictim(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Damaged, VICTIM).First(e => e.OtherUnitId == STABBER);
        }

        [Test]
        public void ABackstabberDealsDoubleDamageToATargetThatIsAttackingSomeoneElse()
        {
            BattleEvent hit = FirstHitOnTheVictim(FightWithADecoy(UnitPassive.Backstab));

            Assert.That(hit.Amount, Is.EqualTo(DAMAGE * SimulationRules.BACKSTAB_MULTIPLIER));
            Assert.That(hit.IsBackstab, Is.True);
        }

        [Test]
        public void AUnitWithoutThePassiveDealsOrdinaryDamageInTheSameFight()
        {
            BattleEvent hit = FirstHitOnTheVictim(FightWithADecoy(UnitPassive.None));

            Assert.That(hit.Amount, Is.EqualTo(DAMAGE));
            Assert.That(hit.IsBackstab, Is.False);
        }

        [Test]
        public void ATargetThatIsAttackingTheBackstabberTakesOrdinaryDamage()
        {
            BattleResult result = Fight(TeamOf(Place(Stabber(UnitPassive.Backstab), 3, 2)), TeamOf(Place(Victim(), 3, 3)));

            BattleEvent hit = EventsOf(result, BattleEventType.Damaged, 1).First(e => e.OtherUnitId == 0);
            Assert.That(hit.Amount, Is.EqualTo(DAMAGE));
            Assert.That(hit.IsBackstab, Is.False);
        }

        [Test]
        public void EveryBasicAttackOnABusyTargetIsDoubled()
        {
            BattleResult result = FightWithADecoy(UnitPassive.Backstab);

            var hits = EventsOf(result, BattleEventType.Damaged, VICTIM).Where(e => e.OtherUnitId == STABBER).ToList();
            Assert.That(hits.Count, Is.GreaterThan(1));
            Assert.That(hits.All(e => e.Amount == DAMAGE * SimulationRules.BACKSTAB_MULTIPLIER && e.IsBackstab), Is.True);
        }

        [Test]
        public void TheDoubleDamageScalesWithRankAndIsCutByArmor()
        {
            UnitDefinition armored = new UnitDefinition("Armored", TestUnits.BIG_HP, 1, armor: 100, attackRange: 6, critEvery: 0);
            TeamSetup teamA = TeamOf(Place(Stabber(UnitPassive.Backstab), 3, 0, rank: 5), Place(TestUnits.Turret(), 3, 2));
            BattleResult result = Fight(teamA, TeamOf(Place(armored, 3, 3)));

            int rankFiveDamage = SimulationRules.ScaleByRank(DAMAGE, 5) * SimulationRules.BACKSTAB_MULTIPLIER;
            Assert.That(FirstHitOnTheVictim(result).Amount, Is.EqualTo(rankFiveDamage * 100 / 200));
        }

        [Test]
        public void ABackstabFightPlaysOutTheSameEveryTime()
        {
            uint first = EventHash.Compute(FightWithADecoy(UnitPassive.Backstab).Events);
            uint second = EventHash.Compute(FightWithADecoy(UnitPassive.Backstab).Events);

            Assert.That(second, Is.EqualTo(first));
        }
    }
}
