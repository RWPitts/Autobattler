using System;
using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// The words of the origins: an origin's name, each breakpoint's effect line and the unit card's origin and class line.
    /// The effect lines are in Text.csv under <c>trait.&lt;origin&gt;.small</c> and <c>trait.&lt;origin&gt;.full</c>; their
    /// numbers come from <see cref="TraitRules"/>, filled in through the lines' placeholders. Classes have no breakpoint lines.
    /// </summary>
    public static class TraitText
    {
        private static readonly Dictionary<string, object[]> numbers = BuildNumbers();

        /// <summary>The name text key of an origin, such as <c>origin.radiant.name</c>.</summary>
        public static string NameKeyOf(UnitOrigin origin)
        {
            return OriginNameKeyOf(origin);
        }

        public static string NameOf(UnitOrigin origin)
        {
            return GameText.Get(NameKeyOf(origin));
        }

        /// <summary>The effect line key of an origin's breakpoint (0 the first, 1 the second).</summary>
        public static string BreakpointKeyOf(UnitOrigin origin, int index)
        {
            return "trait." + origin.ToString().ToLowerInvariant() + (index == 0 ? ".small" : ".full");
        }

        /// <summary>A breakpoint's effect line with its numbers filled in.</summary>
        public static string BreakpointLine(UnitOrigin origin, int index)
        {
            return BreakpointLine(origin, index, GameText.Get);
        }

        /// <summary>A breakpoint's effect line with its numbers filled in, from <paramref name="text"/> (a key to its text).</summary>
        public static string BreakpointLine(UnitOrigin origin, int index, Func<string, string> text)
        {
            string key = BreakpointKeyOf(origin, index);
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
                ["trait.hollow.full"] = new object[] { TraitRules.HOLLOW_VEIL_PERCENT },
            };
        }
    }
}
