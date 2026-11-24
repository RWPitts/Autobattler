using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>Every enemy group has one threat that its units really create, each stage's pool mixes threats, and the threat has its text.</summary>
    public class EnemyThreatTests
    {
        private const string CONTENT_PATH = "Assets/Data/Run/Temp_RunContent.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const int HIGH_ARMOR = 15;
        private const int HIGH_MAGIC_RESIST = 15;

        private RunContentAsset asset;
        private RunContent content;

        [SetUp]
        public void LoadContent()
        {
            asset = AssetDatabase.LoadAssetAtPath<RunContentAsset>(CONTENT_PATH);
            Assert.IsNotNull(asset, "Missing " + CONTENT_PATH);
            content = asset.BuildContent();
        }

        [Test]
        public void EveryThreatHasANameAndALineInTheText()
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            foreach (EnemyThreat threat in Enum.GetValues(typeof(EnemyThreat)))
            {
                Assert.That(table.Get(ThreatText.NameKeyOf(threat), "en"), Does.Not.StartWith("#"), threat + " name");
                Assert.That(table.Get(ThreatText.LineKeyOf(threat), "en"), Does.Not.StartWith("#"), threat + " line");
            }

            Assert.That(table.Get("threat.title", "en"), Does.Contain("{0}"));
        }

        [Test]
        public void EveryGroupsUnitsReallyCreateItsThreatFromTheFirstFloor()
        {
            foreach (EnemyGroup group in content.Groups.Groups)
            {
                List<UnitDefinition> start = group.PlacementsOn(group.FirstFloor).Select(p => asset.Units.DefinitionOf(p.UnitId)).ToList();
                List<UnitDefinition> all = group.Placements.Select(p => asset.Units.DefinitionOf(p.UnitId)).ToList();

                Assert.That(CreatesTheThreat(group.Threat, start), Is.True, group.Id + " shows no " + group.Threat + " on its first floor");
                Assert.That(CreatesTheThreat(group.Threat, all), Is.True, group.Id + " has too little " + group.Threat);
            }
        }

        [Test]
        public void EveryStagesPoolMixesAtLeastTwoThreats()
        {
            foreach (GroupStage stage in Enum.GetValues(typeof(GroupStage)))
            {
                Assert.That(content.Groups.NormalGroups(stage).Select(g => g.Threat).Distinct().Count(), Is.GreaterThanOrEqualTo(2), "normal " + stage);
            }

            Assert.That(content.Groups.EliteGroups(GroupStage.Early).Select(g => g.Threat).Distinct().Count(), Is.GreaterThanOrEqualTo(2), "early elites");
            Assert.That(content.Groups.EliteGroups(GroupStage.Late).Select(g => g.Threat).Distinct().Count(), Is.GreaterThanOrEqualTo(2), "late elites");
        }

        [Test]
        public void EveryThreatAppearsInTheNormalGroupsOfTheAct()
        {
            var seen = new HashSet<EnemyThreat>(content.Groups.Groups.Where(g => g.Kind == GroupKind.Normal).Select(g => g.Threat));

            foreach (EnemyThreat threat in Enum.GetValues(typeof(EnemyThreat)))
            {
                Assert.That(seen, Does.Contain(threat));
            }
        }

        [Test]
        public void TheGroupAssetCarriesTheThreatToTheRunRules()
        {
            foreach (EnemyGroupAsset groupAsset in asset.Groups.Groups)
            {
                Assert.AreEqual(groupAsset.Threat, groupAsset.ToGroup().Threat, groupAsset.Id);
            }
        }

        [Test]
        public void ARunTeamsShownOnAFloorHoldsOnlyTheUnitsThatHaveJoinedByThen()
        {
            EnemyGroup group = content.Groups.Groups.First(g => g.Kind == GroupKind.Normal && g.PlacementsOn(g.LastFloor).Count > g.PlacementsOn(g.FirstFloor).Count);
            EnemyGroupAsset groupAsset = asset.Groups.Get(group.Id);

            Assert.That(groupAsset.TeamOnFloor(group.FirstFloor).Placements.Count, Is.EqualTo(group.PlacementsOn(group.FirstFloor).Count), group.Id + " first floor");
            Assert.That(groupAsset.TeamOnFloor(group.LastFloor).Placements.Count, Is.EqualTo(group.PlacementsOn(group.LastFloor).Count), group.Id + " last floor");
            Assert.That(groupAsset.TeamOnFloor(group.LastFloor).Placements.Count, Is.GreaterThan(groupAsset.TeamOnFloor(group.FirstFloor).Placements.Count));
        }

        private static bool CreatesTheThreat(EnemyThreat threat, List<UnitDefinition> units)
        {
            int count = units.Count;
            switch (threat)
            {
                case EnemyThreat.DivesBackLine:
                    return units.Count(IsDiver) >= Math.Min(2, count);
                case EnemyThreat.PunishesBunched:
                    return units.Any(HasAreaDamage);
                case EnemyThreat.Armored:
                    return units.Count(u => u.Armor >= HIGH_ARMOR) * 2 >= count && units.Any(u => u.Armor >= 2 * HIGH_ARMOR);
                case EnemyThreat.Warded:
                    return units.Count(u => u.MagicResist >= HIGH_MAGIC_RESIST) * 3 >= count * 2 && units.Any(u => u.MagicResist > HIGH_MAGIC_RESIST);
                case EnemyThreat.FlanksEdge:
                    return units.Count(u => u.Passive == UnitPassive.Flank) >= Math.Min(2, count);
                default:
                    return units.Any(HealsAllies);
            }
        }

        private static bool IsDiver(UnitDefinition unit)
        {
            return unit.Passive == UnitPassive.Backstab || HasEffect(unit, AbilityEffectKind.Leap);
        }

        private static bool HasAreaDamage(UnitDefinition unit)
        {
            return unit.Ability != null && unit.Ability.Effects.Any(e => e.Kind == AbilityEffectKind.Damage && e.Radius > 0);
        }

        private static bool HealsAllies(UnitDefinition unit)
        {
            return HasEffect(unit, AbilityEffectKind.Heal);
        }

        private static bool HasEffect(UnitDefinition unit, AbilityEffectKind kind)
        {
            return unit.Ability != null && unit.Ability.Effects.Any(e => e.Kind == kind);
        }
    }
}
