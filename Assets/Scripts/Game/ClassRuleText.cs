using System;
using System.Globalization;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// The words of the class rules on the unit card: the heading, each class's rule line and its level-11 upgrade line. The lines are
    /// in Text.csv under <c>class_rule.&lt;class&gt;.base</c> and <c>class_rule.&lt;class&gt;.upgrade</c>; their numbers come from
    /// <see cref="TraitRules"/>. It also holds the card's two rule questions, so the rule block and the Ranger's range agree: whether a
    /// unit has a rule at all, and whether its upgrade is on.
    /// </summary>
    public static class ClassRuleText
    {
        /// <summary>
        /// Whether a unit carries a class rule. A Monster has none, and neither has a unit grown in the fight (a treant is a Druid by
        /// its definition, but the simulation gives it no rule).
        /// </summary>
        public static bool HasRule(UnitDefinition definition, bool isGrown)
        {
            return !isGrown && definition.ClassId >= ClassIds.PALADIN && definition.ClassId <= ClassIds.BARBARIAN;
        }

        /// <summary>Whether a unit of this level has its class's upgrade on.</summary>
        public static bool IsUpgradeOn(int rank)
        {
            return rank >= TraitRules.CLASS_UPGRADE_LEVEL;
        }

        /// <summary>The attack range the card shows: the definition's, plus the Ranger upgrade's extra cell once it is on.</summary>
        public static int RangeOf(UnitDefinition definition, int rank, bool isGrown)
        {
            bool hasUpgrade = HasRule(definition, isGrown) && definition.ClassId == ClassIds.RANGER && IsUpgradeOn(rank);
            return definition.AttackRange + (hasUpgrade ? TraitRules.RANGER_BONUS_RANGE : 0);
        }

        /// <summary>The Thorns number of a Druid's thornbush: the same rank scaling the fight gives it. Below the upgrade's level it shows the number the upgrade will have.</summary>
        public static int ThornbushThorns(int rank)
        {
            return SimulationRules.ScaleByRank(TraitRules.DRUID_THORNBUSH_THORNS, Math.Max(rank, TraitRules.CLASS_UPGRADE_LEVEL));
        }

        /// <summary>The heading of the block, such as "Paladin rule".</summary>
        public static string Title(UnitClass unitClass, Func<string, string> text)
        {
            return string.Format(CultureInfo.InvariantCulture, text("class_rule.title"), text(ClassText.KeyOf(unitClass)));
        }

        /// <summary>The line of the class's rule.</summary>
        public static string BaseLine(UnitClass unitClass, Func<string, string> text)
        {
            return string.Format(CultureInfo.InvariantCulture, text(KeyOf(unitClass, "base")), BaseNumbers(unitClass));
        }

        /// <summary>The line of the class's upgrade, led by its level ("Level 11: ..."). <paramref name="rank"/> only matters to the Druid's Thorns.</summary>
        public static string UpgradeLine(UnitClass unitClass, int rank, Func<string, string> text)
        {
            return string.Format(CultureInfo.InvariantCulture, text("class_rule.upgrade"), TraitRules.CLASS_UPGRADE_LEVEL, UpgradeText(unitClass, rank, text));
        }

        /// <summary>The class's upgrade without its level, for a box that is already led by it.</summary>
        public static string UpgradeText(UnitClass unitClass, int rank, Func<string, string> text)
        {
            return string.Format(CultureInfo.InvariantCulture, text(KeyOf(unitClass, "upgrade")), UpgradeNumbers(unitClass, rank));
        }

        public static string Title(UnitClass unitClass)
        {
            return Title(unitClass, GameText.Get);
        }

        public static string BaseLine(UnitClass unitClass)
        {
            return BaseLine(unitClass, GameText.Get);
        }

        public static string UpgradeLine(UnitClass unitClass, int rank)
        {
            return UpgradeLine(unitClass, rank, GameText.Get);
        }

        private static string KeyOf(UnitClass unitClass, string part)
        {
            return "class_rule." + unitClass.ToString().ToLowerInvariant() + "." + part;
        }

        private static float Seconds(int ticks)
        {
            return ticks / (float)SimulationRules.TICKS_PER_SECOND;
        }

        private static object[] BaseNumbers(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Paladin: return new object[] { TraitRules.PALADIN_SHIELD_PERCENT };
                case UnitClass.Druid: return new object[] { TraitRules.DRUID_THORNBUSH_HP_PERCENT };
                case UnitClass.Wizard: return new object[] { TraitRules.WIZARD_START_MANA };
                case UnitClass.Ranger: return new object[] { TraitRules.RANGER_DAMAGE_PER_CELL_PERCENT };
                case UnitClass.Warlock: return new object[] { Seconds(TraitRules.WARLOCK_CURSE_TICKS), TraitRules.CURSE_DAMAGE_PERCENT };
                case UnitClass.Barbarian: return new object[] { TraitRules.BARBARIAN_PER_ENEMY_PERCENT, TraitRules.BARBARIAN_MAX_ENEMIES };
                default: return Array.Empty<object>();
            }
        }

        private static object[] UpgradeNumbers(UnitClass unitClass, int rank)
        {
            switch (unitClass)
            {
                case UnitClass.Paladin: return new object[] { TraitRules.PALADIN_SHIELD_PERCENT };
                case UnitClass.Druid: return new object[] { ThornbushThorns(rank) };
                case UnitClass.Wizard: return new object[] { TraitRules.WIZARD_SHARE_MANA };
                case UnitClass.Ranger: return new object[] { TraitRules.RANGER_BONUS_RANGE };
                case UnitClass.Barbarian: return new object[] { TraitRules.BARBARIAN_PER_ENEMY_PERCENT, TraitRules.BARBARIAN_MAX_ENEMIES };
                case UnitClass.Rogue: return new object[] { Seconds(TraitRules.ROGUE_STEALTH_TICKS) };
                default: return Array.Empty<object>();
            }
        }
    }
}
