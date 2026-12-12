using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The second effects of step 5p.3 as the unit assets and Text.csv hold them: the base move and all six branch moves of the Pyromancer, the
    /// Marauder and the Priest carry their new effect last, their lines and the seven Pickpocket passives' lines read right, and the display's
    /// mana follows the simulation's while a Pickpocket's hits slow it.
    /// </summary>
    public class SecondEffectDataTests
    {
        private const string UNITS = "Assets/Data/Units/Temp_";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const int NEVER_FULL = 100000;

        private static readonly MoveForm[] FORMS =
        {
            MoveForm.Base,
            new MoveForm(PickOption.First), new MoveForm(PickOption.First, PickOption.First), new MoveForm(PickOption.First, PickOption.Second),
            new MoveForm(PickOption.Second), new MoveForm(PickOption.Second, PickOption.First), new MoveForm(PickOption.Second, PickOption.Second),
        };

        private static readonly object[] UNIT_EFFECTS =
        {
            new object[] { "Pyromancer", AbilityEffectKind.BurnCell, "cell" },
            new object[] { "Marauder", AbilityEffectKind.AttackSpeedPerHit, "10% faster" },
            new object[] { "Priest", AbilityEffectKind.Cleanse, "free each" },
        };

        private static readonly UnitPassive[] PICKPOCKETS =
        {
            UnitPassive.Pickpocket, UnitPassive.Snatch, UnitPassive.LightFingers, UnitPassive.GangUp, UnitPassive.DenOfThieves, UnitPassive.Distract,
            UnitPassive.CutAndRun,
        };

        private static UnitAsset Load(string unit)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(UNITS + unit + ".asset");
            Assert.IsNotNull(asset, "Missing " + unit);
            return asset;
        }

        private static string Text(string key)
        {
            return GameTextTable.Parse(File.ReadAllText(TEXT_PATH)).Get(key, GameTextTable.FALLBACK_LANGUAGE);
        }

        [TestCaseSource(nameof(UNIT_EFFECTS))]
        public void TheBaseMoveAndAllSixBranchMovesEndWithTheSecondEffect(string unit, AbilityEffectKind kind, string phrase)
        {
            UnitAsset asset = Load(unit);

            foreach (MoveForm form in FORMS)
            {
                IReadOnlyList<AbilityEffect> effects = asset.ToDefinition(form).Ability.Effects;
                Assert.That(effects[effects.Count - 1].Kind, Is.EqualTo(kind), unit + " " + form.Branch + "/" + form.Upgrade);
                Assert.That(effects.Count(e => e.Kind == kind), Is.EqualTo(1));
            }
        }

        [Test]
        public void ThePriestsCleanseReachesAsFarAsItsHeal()
        {
            UnitAsset asset = Load("Priest");

            foreach (MoveForm form in FORMS)
            {
                IReadOnlyList<AbilityEffect> effects = asset.ToDefinition(form).Ability.Effects;
                Assert.That(effects.Single(e => e.Kind == AbilityEffectKind.Cleanse).Radius, Is.EqualTo(effects.Single(e => e.Kind == AbilityEffectKind.Heal).Radius));
            }
        }

        [TestCaseSource(nameof(UNIT_EFFECTS))]
        public void EveryMovesLineMentionsTheSecondEffectAndHasAllItsNumbers(string unit, AbilityEffectKind kind, string phrase)
        {
            UnitAsset asset = Load(unit);

            foreach (MoveForm form in FORMS)
            {
                string line = AbilitySummary.Build(asset.ToDefinition(form), 1, Text);
                Assert.That(line, Does.Contain(phrase), unit + " " + form.Branch + "/" + form.Upgrade);
                Assert.That(line, Does.Not.Contain("#").And.Not.Contain("{"));
            }
        }

        [Test]
        public void HoldOnsSecondsStillFillAfterTheCleanseShiftedTheRider()
        {
            UnitDefinition holdOn = Load("Priest").ToDefinition(new MoveForm(PickOption.Second, PickOption.Second));

            string line = AbilitySummary.Build(holdOn, 1, Text);

            Assert.That(line, Does.Match(@"for \d+(\.\d)? s they can't drop below 1 HP"));
        }

        [Test]
        public void TheFlushOutLineAndTheBloodlettingLineKeepTheirOwnNumbers()
        {
            string flush = AbilitySummary.Build(Load("Pyromancer").ToDefinition(new MoveForm(PickOption.Second, PickOption.Second)), 1, Text);
            string blood = AbilitySummary.Build(Load("Marauder").ToDefinition(new MoveForm(PickOption.First, PickOption.Second)), 1, Text);

            Assert.That(flush, Does.Contain("pull them 1 cell forward").And.Contain("new cell burns"));
            Assert.That(blood, Does.Match(@"heals for \d+% of the damage dealt, and it attacks 10% faster"));
        }

        [TestCaseSource(nameof(PICKPOCKETS))]
        public void EveryPickpocketPassivesLineTellsTheManaSlow(UnitPassive passive)
        {
            var unit = new UnitDefinition("Thief", 100, 1, passive: passive);

            string line = AbilitySummary.Build(unit, 1, Text);

            Assert.That(PassiveFamily.Pickpockets(passive), Is.True);
            Assert.That(line, Does.Contain("halves the target's mana gain for 3 s"));
            Assert.That(line, Does.Not.Contain("#"));
        }

        [Test]
        public void TheDisplaysManaFollowsTheSimulationsWhilePickpocketsSlowIt()
        {
            var hold = new AbilityDefinition("Hold", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));
            UnitDefinition Thief(UnitPassive passive, int interval) => new UnitDefinition("Thief", 100000, 1, attackRange: 6, attackInterval: interval, critEvery: 0, passive: passive);
            UnitDefinition Target(int interval) => new UnitDefinition("Target", 100000, 1, attackRange: 6, attackInterval: interval, critEvery: 0, maxMana: NEVER_FULL, ability: hold);
            var teamA = new TeamSetup(new[]
            {
                new UnitPlacement(Thief(UnitPassive.Pickpocket, 25), 1, new Cell(5, 0)),
                new UnitPlacement(Thief(UnitPassive.Snatch, 100), 1, new Cell(0, 2)),
            });
            var teamB = new TeamSetup(new[]
            {
                new UnitPlacement(Target(30), 1, new Cell(5, 3)),
                new UnitPlacement(Target(45), 1, new Cell(0, 3)),
            });

            BattleResult result = BattleEngine.Simulate(5, teamA, teamB);
            var states = new UnitDisplayState[result.Units.Count];
            for (int i = 0; i < states.Length; i++)
            {
                UnitDefinition definition = result.Units[i].Definition;
                states[i] = new UnitDisplayState(result.Units[i].MaxHp, definition.Ability != null ? definition.MaxMana : 0);
            }

            foreach (BattleEvent battleEvent in result.Events)
            {
                if (battleEvent.UnitId != BattleEvent.NO_UNIT)
                {
                    states[battleEvent.UnitId].Apply(battleEvent);
                }
            }

            Assert.That(result.Events.Any(e => e.Type == BattleEventType.StatusApplied && e.Status == StatusKind.ManaSlow), Is.True, "the hits slow the targets");
            Assert.That(result.Events.Any(e => e.Type == BattleEventType.StatusEnded && e.Status == StatusKind.ManaSlow), Is.True, "and the slow wears off between hits");
            Assert.That(result.Units[2].Mana, Is.GreaterThan(0));
            for (int i = 0; i < states.Length; i++)
            {
                Assert.AreEqual(result.Units[i].Mana, states[i].Mana, "mana of unit " + i);
                Assert.AreEqual(result.Units[i].Hp, states[i].Hp, "HP of unit " + i);
            }
        }
    }
}
