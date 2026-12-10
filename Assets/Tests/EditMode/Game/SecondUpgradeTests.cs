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
    /// <summary>
    /// The 21 level-14 second upgrades built from the effects kit (step 5j.2 H1): each is its branch's move plus one new effect
    /// (or trigger), has its text, shows as the second card of the level-14 pick, and fights with its move.
    /// </summary>
    public class SecondUpgradeTests
    {
        private const string UNITS = "Assets/Data/Units/Temp_";
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const int NEVER_FULL = 100000;

        /// <summary>Unit, branch, key of the upgrade's name and line, and the effect it adds (null: Blood Price adds a trigger).</summary>
        private static readonly object[] UPGRADES =
        {
            new object[] { "Crusader", PickOption.First, "shield_bash", AbilityEffectKind.Push },
            new object[] { "Crusader", PickOption.Second, "rallying_strike", AbilityEffectKind.Shield },
            new object[] { "Stormcaller", PickOption.First, "static_field", AbilityEffectKind.Push },
            new object[] { "Stormcaller", PickOption.Second, "chain_lance", AbilityEffectKind.Arc },
            new object[] { "Pyromancer", PickOption.First, "searing_ward", AbilityEffectKind.Burn },
            new object[] { "Pyromancer", PickOption.Second, "flush_out", AbilityEffectKind.Push },
            new object[] { "Trapper", PickOption.First, "hamstring", AbilityEffectKind.Chill },
            new object[] { "Trapper", PickOption.Second, "lane_sweep", AbilityEffectKind.Push },
            new object[] { "Longbow", PickOption.First, "disrupting_volley", AbilityEffectKind.DrainMana },
            new object[] { "Longbow", PickOption.Second, "poison_arrows", AbilityEffectKind.Poison },
            new object[] { "Rootcaller", PickOption.First, "silencing_vines", AbilityEffectKind.DrainMana },
            new object[] { "Rootcaller", PickOption.Second, "dragging_roots", AbilityEffectKind.Push },
            new object[] { "Nightblade", PickOption.First, "crippling_leap", AbilityEffectKind.Root },
            new object[] { "Nightblade", PickOption.Second, "expose", AbilityEffectKind.Hex },
            new object[] { "Hexer", PickOption.First, "enfeeble", AbilityEffectKind.Chill },
            new object[] { "Hexer", PickOption.Second, "hex_snare", AbilityEffectKind.Root },
            new object[] { "Plaguebringer", PickOption.First, "rot", AbilityEffectKind.Hex },
            new object[] { "Cultist", PickOption.First, "draining_bolt", AbilityEffectKind.Lifesteal },
            new object[] { "Cultist", PickOption.Second, "blood_price", null },
            new object[] { "Marauder", PickOption.First, "bloodletting", AbilityEffectKind.Lifesteal },
            new object[] { "Marauder", PickOption.Second, "shove", AbilityEffectKind.Push },
        };

        private static int Level => RunRules.PickLevel(PromotionPick.Upgrade);

        private static UnitAsset Load(string unit)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(UNITS + unit + ".asset");
            Assert.IsNotNull(asset, "Missing " + unit);
            return asset;
        }

        [TestCaseSource(nameof(UPGRADES))]
        public void TheUpgradeIsTheBranchMovePlusItsNewPiece(string unit, PickOption branch, string key, AbilityEffectKind? added)
        {
            UnitAsset asset = Load(unit);
            AbilityDefinition move = asset.ToDefinition(new MoveForm(branch)).Ability;
            AbilityDefinition upgrade = asset.ToDefinition(new MoveForm(branch, PickOption.Second)).Ability;

            Assert.IsTrue((branch == PickOption.First ? asset.FirstPromotion : asset.SecondPromotion).HasSecondUpgrade);
            Assert.AreEqual("ability." + key + ".name", upgrade.Name);
            Assert.AreEqual("ability.line." + key, upgrade.LineKey);
            Assert.AreEqual(move.Targeting, upgrade.Targeting);
            Assert.AreEqual(move.Trigger, upgrade.Trigger, "it keeps the branch move's trigger");
            Assert.That(move.Effects.Select(e => e.Kind), Is.SubsetOf(upgrade.Effects.Select(e => e.Kind)), "it keeps the branch move's effects");
            if (added == null)
            {
                Assert.AreEqual(move.Effects.Count, upgrade.Effects.Count);
                Assert.AreEqual(AbilityTrigger.FirstBelowHalfHp, upgrade.SecondTrigger);
            }
            else
            {
                Assert.AreEqual(move.Effects.Count + 1, upgrade.Effects.Count);
                Assert.That(upgrade.Effects.Select(e => e.Kind), Has.Member(added.Value));
            }
        }

        [TestCaseSource(nameof(UPGRADES))]
        public void TheLevel14PickShowsTheUpgradeAsItsSecondCard(string unit, PickOption branch, string key, AbilityEffectKind? added)
        {
            UnitAsset asset = Load(unit);
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            string Text(string textKey) => table.Get(textKey, GameTextTable.FALLBACK_LANGUAGE);

            CatalogEntry entry = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH).BuildCatalog().Entries.Single(e => e.Id == asset.NameKey);
            PromotionCard card = PromotionCards.ForUpgrade(asset, branch, PickOption.Second, Level, Text);

            Assert.IsTrue(entry.Options.Has(PromotionPick.Upgrade, branch, PickOption.Second), "2 cards at level 14");
            Assert.AreEqual(PickOption.Second, card.Option);
            Assert.AreEqual(Text("ability." + key + ".name"), card.Name);
            Assert.That(card.Name, Does.Not.StartWith("#"), "the name's text exists");
            Assert.That(card.Line, Does.Not.Contain("#").And.Not.Contain("{"), "the line's text exists and every number is filled");
        }

        [TestCaseSource(nameof(UPGRADES))]
        public void TheUpgradedUnitFightsWithItsMove(string unit, PickOption branch, string key, AbilityEffectKind? added)
        {
            UnitDefinition upgraded = Load(unit).ToDefinition(new MoveForm(branch, PickOption.Second));
            BattleResult result = BattleEngine.Simulate(3, new TeamSetup(new[] { new UnitPlacement(upgraded, Level, new Cell(3, 1)) }), Enemies());

            List<BattleEvent> casts = result.Events.Where(e => e.Type == BattleEventType.Cast && e.UnitId == 0).ToList();
            Assert.That(casts, Is.Not.Empty, "it casts its upgraded move");
            if (added != null)
            {
                Assert.That(result.Events.Any(e => ShowsTheNewPiece(e, added.Value, casts)), Is.True, "the new " + added + " effect lands");
            }
        }

        /// <summary>Three melee enemies in front and a shooter behind, all with a mana bar that never fills, so a mana drain shows.</summary>
        private static TeamSetup Enemies()
        {
            var hold = new AbilityDefinition("Hold", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));
            var melee = new UnitDefinition("Melee", 20000, 10, maxMana: NEVER_FULL, ability: hold);
            var shooter = new UnitDefinition("Shooter", 20000, 10, attackRange: 6, maxMana: NEVER_FULL, ability: hold);
            return new TeamSetup(new[]
            {
                new UnitPlacement(melee, 1, new Cell(2, 3)),
                new UnitPlacement(melee, 1, new Cell(3, 3)),
                new UnitPlacement(melee, 1, new Cell(4, 3)),
                new UnitPlacement(shooter, 1, new Cell(3, 5)),
            });
        }

        /// <summary>Whether the event is the new effect landing from unit 0 (an arc is a magic hit; the engine tests cover its target).</summary>
        private static bool ShowsTheNewPiece(BattleEvent e, AbilityEffectKind added, List<BattleEvent> casts)
        {
            switch (added)
            {
                case AbilityEffectKind.Push:
                    return e.Type == BattleEventType.Moved && e.IsForced && e.UnitId != 0;
                case AbilityEffectKind.Shield:
                    return e.Type == BattleEventType.ShieldApplied && e.OtherUnitId == 0;
                case AbilityEffectKind.Arc:
                    return e.Type == BattleEventType.Damaged && e.OtherUnitId == 0 && e.DamageType == DamageType.Magic;
                case AbilityEffectKind.Burn:
                    return e.Type == BattleEventType.BurnApplied && e.OtherUnitId == 0;
                case AbilityEffectKind.DrainMana:
                    return e.Type == BattleEventType.ManaChanged && e.UnitId != 0 && e.Amount == 0 && casts.Any(c => c.Tick == e.Tick);
                case AbilityEffectKind.Lifesteal:
                    return e.Type == BattleEventType.Healed && e.UnitId == 0 && e.OtherUnitId == 0;
                case AbilityEffectKind.Poison:
                    return e.Type == BattleEventType.PoisonApplied && e.OtherUnitId == 0;
                case AbilityEffectKind.Chill:
                    return IsStatusFromCaster(e, StatusKind.Chill);
                case AbilityEffectKind.Root:
                    return IsStatusFromCaster(e, StatusKind.Root);
                case AbilityEffectKind.Hex:
                    return IsStatusFromCaster(e, StatusKind.Hex);
                default:
                    throw new ArgumentOutOfRangeException(nameof(added), added, "No check for this effect.");
            }
        }

        private static bool IsStatusFromCaster(BattleEvent e, StatusKind status)
        {
            return e.Type == BattleEventType.StatusApplied && e.OtherUnitId == 0 && e.Status == status;
        }
    }
}
