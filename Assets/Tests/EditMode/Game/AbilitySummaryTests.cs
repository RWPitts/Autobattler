using System.IO;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>The inspector's ability line, built from the real Text.csv templates.</summary>
    public class AbilitySummaryTests
    {
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        private GameTextTable table;

        [SetUp]
        public void LoadText()
        {
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
        }

        [Test]
        public void AUnitWithoutAnAbilitySaysSo()
        {
            Assert.That(Summary(UnitWith(null), 1), Is.EqualTo("No ability"));
        }

        [Test]
        public void AUnitWithABackstabPassiveSaysItsMoveInOneLine()
        {
            var unit = new UnitDefinition("u", 100, 10, passive: UnitPassive.Backstab);

            Assert.That(Summary(unit, 1), Is.EqualTo("Deals double damage to a target that is attacking someone else."));
            Assert.That(table.Get(AbilitySummary.MoveNameKey(unit), "en"), Is.EqualTo("Backstab"));
        }

        [Test]
        public void AUnitWithNeitherAnAbilityNorAPassiveHasNoMoveName()
        {
            Assert.That(AbilitySummary.MoveNameKey(UnitWith(null)), Is.Null);
        }

        [Test]
        public void AreaDamageNamesItsTypeAndAmount()
        {
            UnitDefinition unit = UnitWith(new AbilityDefinition("a", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 90, 1)), 60);

            Assert.That(Summary(unit, 1), Is.EqualTo("At 60 mana: 90 magic damage to an area around the target"));
        }

        [Test]
        public void SingleTargetDamageDoesNotMentionAnArea()
        {
            UnitDefinition unit = UnitWith(new AbilityDefinition("a", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 70)), 80);

            Assert.That(Summary(unit, 1), Is.EqualTo("At 80 mana: 70 physical damage"));
        }

        [Test]
        public void AHealNamesTheMostHurtAlly()
        {
            UnitDefinition unit = UnitWith(new AbilityDefinition("a", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(100)), 40);

            Assert.That(Summary(unit, 1), Is.EqualTo("At 40 mana: heal the most-hurt ally for 100"));
        }

        [Test]
        public void ALeapIsFollowedByItsDamage()
        {
            UnitDefinition unit = UnitWith(new AbilityDefinition("a", AbilityTargeting.EnemyBackline, AbilityEffect.Leap(), AbilityEffect.Damage(DamageType.Physical, 120)), 50);

            Assert.That(Summary(unit, 1), Is.EqualTo("At 50 mana: leap to the enemy backline, then 120 physical damage"));
        }

        [Test]
        public void StunAndRootShowSecondsFromTicks()
        {
            UnitDefinition stun = UnitWith(new AbilityDefinition("a", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 50), AbilityEffect.Stun(30)), 60);
            UnitDefinition root = UnitWith(new AbilityDefinition("a", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 50), AbilityEffect.Root(40)), 60);

            Assert.That(Summary(stun, 1), Is.EqualTo("At 60 mana: 50 physical damage, then stun for 1.5 s"));
            Assert.That(Summary(root, 1), Is.EqualTo("At 60 mana: 50 physical damage, then root for 2 s"));
        }

        [Test]
        public void AmountsFollowTheRankButDurationsDoNot()
        {
            UnitDefinition unit = UnitWith(new AbilityDefinition("a", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Physical, 100), AbilityEffect.Stun(30)), 60);

            string rankTwo = Summary(unit, 2);

            Assert.That(rankTwo, Is.EqualTo("At 60 mana: " + SimulationRules.ScaleByRank(100, 2) + " physical damage, then stun for 1.5 s"));
            Assert.That(Summary(unit, 3), Does.Contain(SimulationRules.ScaleByRank(100, 3) + " physical damage"));
        }

        [Test]
        public void EveryEffectKindHasText()
        {
            foreach (AbilityEffectKind kind in System.Enum.GetValues(typeof(AbilityEffectKind)))
            {
                AbilityEffect effect = EffectOf(kind);
                AbilityTargeting targeting = kind == AbilityEffectKind.Heal ? AbilityTargeting.MostHurtAlly
                    : kind == AbilityEffectKind.Leap ? AbilityTargeting.EnemyBackline : AbilityTargeting.CurrentTarget;
                UnitDefinition unit = UnitWith(new AbilityDefinition("a", targeting, effect));

                Assert.That(Summary(unit, 1), Does.Not.Contain("#"), kind.ToString());
            }
        }

        private string Summary(UnitDefinition unit, int stars)
        {
            return AbilitySummary.Build(unit, stars, key => table.Get(key, "en"));
        }

        private static UnitDefinition UnitWith(AbilityDefinition ability, int maxMana = 100)
        {
            return new UnitDefinition("unit.test", 100, 10, maxMana: maxMana, ability: ability);
        }

        private static AbilityEffect EffectOf(AbilityEffectKind kind)
        {
            switch (kind)
            {
                case AbilityEffectKind.Damage:
                    return AbilityEffect.Damage(DamageType.Magic, 10);
                case AbilityEffectKind.Heal:
                    return AbilityEffect.Heal(10);
                case AbilityEffectKind.Leap:
                    return AbilityEffect.Leap();
                case AbilityEffectKind.Stun:
                    return AbilityEffect.Stun(20);
                default:
                    return AbilityEffect.Root(20);
            }
        }
    }
}
