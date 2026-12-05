using System;
using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// The words of the traits: a trait's name, each breakpoint's effect line and the unit card's origin and class line.
    /// The effect lines are in Text.csv under <c>trait.&lt;name&gt;.small</c> and <c>trait.&lt;name&gt;.full</c>; their
    /// numbers come from <see cref="TraitRules"/>, filled in through the lines' placeholders.
    /// </summary>
    public static class TraitText
    {
        private static readonly Dictionary<string, object[]> numbers = BuildNumbers();

        /// <summary>The name text key of a trait: <c>class.paladin</c> or <c>origin.radiant.name</c>.</summary>
        public static string NameKeyOf(Trait trait)
        {
            return trait.IsClass ? ClassText.KeyOf(trait.Class) : OriginNameKeyOf(trait.Origin);
        }

        public static string NameOf(Trait trait)
        {
            return GameText.Get(NameKeyOf(trait));
        }

        /// <summary>The effect line key of a trait's breakpoint (0 the first, 1 the second).</summary>
        public static string BreakpointKeyOf(Trait trait, int index)
        {
            return "trait." + trait.ToString().ToLowerInvariant() + (index == 0 ? ".small" : ".full");
        }

        /// <summary>A breakpoint's effect line with its numbers filled in.</summary>
        public static string BreakpointLine(Trait trait, int index)
        {
            return BreakpointLine(trait, index, GameText.Get);
        }

        /// <summary>A breakpoint's effect line with its numbers filled in, from <paramref name="text"/> (a key to its text).</summary>
        public static string BreakpointLine(Trait trait, int index, Func<string, string> text)
        {
            string key = BreakpointKeyOf(trait, index);
            object[] values = numbers.TryGetValue(key, out object[] found) ? found : Array.Empty<object>();
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, text(key), values);
        }

        /// <summary>The unit card's line under the name: origin and class ("Radiant Paladin"), or only the class for a unit without an origin.</summary>
        public static string CardLine(UnitOrigin origin, UnitClass unitClass, Func<string, string> text)
        {
            string className = text(ClassText.KeyOf(unitClass));
            if (origin == UnitOrigin.None)
            {
                return className;
            }

            return string.Format(System.Globalization.CultureInfo.InvariantCulture, text("trait.card_line"), text(OriginNameKeyOf(origin)), className);
        }

        private static string OriginNameKeyOf(UnitOrigin origin)
        {
            return "origin." + origin.ToString().ToLowerInvariant() + ".name";
        }

        private static float Seconds(int ticks)
        {
            return ticks / (float)SimulationRules.TICKS_PER_SECOND;
        }

        private static Dictionary<string, object[]> BuildNumbers()
        {
            return new Dictionary<string, object[]>
            {
                ["trait.radiant.small"] = new object[] { TraitRules.RADIANT_HEAL_PERCENT },
                ["trait.radiant.full"] = new object[] { TraitRules.RADIANT_FULL_HEAL_PERCENT, TraitRules.RADIANT_FULL_RANGE },
                ["trait.frostborn.small"] = new object[] { Seconds(TraitRules.CHILL_TICKS), TraitRules.CHILL_SLOW_PERCENT },
                ["trait.frostborn.full"] = new object[] { TraitRules.FROSTBORN_CHILLS_TO_FREEZE, Seconds(TraitRules.FROSTBORN_FREEZE_TICKS) },
                ["trait.emberborn.small"] = new object[] { TraitRules.EMBERBORN_BURN_PER_PULSE },
                ["trait.stormborn.small"] = new object[] { Seconds(TraitRules.STORMBORN_BURST_TICKS), TraitRules.STORMBORN_BURST_PERCENT },
                ["trait.stormborn.full"] = new object[] { TraitRules.STORMBORN_ARC_EVERY, TraitRules.STORMBORN_ARC_PERCENT },
                ["trait.feyborn.full"] = new object[] { Seconds(TraitRules.FEYBORN_CHARM_TICKS) },
                ["trait.hollow.small"] = new object[] { TraitRules.HOLLOW_HEAL_PERCENT },
                ["trait.hollow.full"] = new object[] { TraitRules.HOLLOW_SAVE_HEAL_PERCENT },
                ["trait.paladin.small"] = new object[] { TraitRules.PALADIN_SHIELD_PERCENT },
                ["trait.paladin.full"] = new object[] { TraitRules.PALADIN_SHIELD_PERCENT },
                ["trait.druid.small"] = new object[] { TraitRules.DRUID_THORNBUSH_HP_PERCENT },
                ["trait.druid.full"] = new object[] { TraitRules.DRUID_THORNBUSH_THORNS },
                ["trait.wizard.small"] = new object[] { TraitRules.WIZARD_START_MANA },
                ["trait.wizard.full"] = new object[] { TraitRules.WIZARD_SHARE_MANA },
                ["trait.ranger.small"] = new object[] { TraitRules.RANGER_DAMAGE_PER_CELL_PERCENT },
                ["trait.ranger.full"] = new object[] { TraitRules.RANGER_BONUS_RANGE },
                ["trait.warlock.small"] = new object[] { Seconds(TraitRules.WARLOCK_CURSE_TICKS), TraitRules.CURSE_DAMAGE_PERCENT },
                ["trait.barbarian.small"] = new object[] { TraitRules.BARBARIAN_PER_ENEMY_PERCENT, TraitRules.BARBARIAN_MAX_ENEMIES },
                ["trait.barbarian.full"] = new object[] { TraitRules.BARBARIAN_PER_ENEMY_PERCENT, TraitRules.BARBARIAN_MAX_ENEMIES },
                ["trait.rogue.full"] = new object[] { Seconds(TraitRules.ROGUE_STEALTH_TICKS) },
            };
        }
    }
}
