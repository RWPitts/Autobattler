using System;
using System.Globalization;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// Builds the inspector's one-line description of a unit's ability, such as "At 60 mana: 90 magic damage to an area
    /// around the target", from the ability's effects. Amounts use the unit's rank. Every word comes from a
    /// Text.csv template (<c>ability.summary.*</c>, <c>ability.effect.*</c>), looked up through the function it is given.
    /// </summary>
    public static class AbilitySummary
    {
        /// <param name="text">Turns a text key into its template, such as <c>GameText.Get</c>.</param>
        public static string Build(UnitDefinition definition, int rank, Func<string, string> text)
        {
            AbilityDefinition ability = definition.Ability;
            if (ability == null)
            {
                return text(PassiveLineKey(definition.Passive) ?? "ability.summary.none");
            }

            string description = null;
            foreach (AbilityEffect effect in ability.Effects)
            {
                string phrase = Describe(effect, rank, text);
                description = description == null ? phrase : Fill(text("ability.summary.then"), description, phrase);
            }

            return Fill(text("ability.summary.format"), definition.MaxMana, description);
        }

        /// <summary>The text key of the name of the unit's one move (its ability, or failing that its passive), or null when it has none.</summary>
        public static string MoveNameKey(UnitDefinition definition)
        {
            return definition.Ability != null ? definition.Ability.Name : PassiveNameKey(definition.Passive);
        }

        private static string PassiveNameKey(UnitPassive passive)
        {
            return passive == UnitPassive.Backstab ? "passive.backstab.name" : null;
        }

        private static string PassiveLineKey(UnitPassive passive)
        {
            return passive == UnitPassive.Backstab ? "passive.backstab.line" : null;
        }

        private static string Describe(AbilityEffect effect, int rank, Func<string, string> text)
        {
            int scaled = SimulationRules.ScaleByRank(effect.Amount, rank);
            switch (effect.Kind)
            {
                case AbilityEffectKind.Damage:
                    string template = text(effect.Radius > 0 ? "ability.effect.damage_area" : "ability.effect.damage");
                    return Fill(template, scaled, text(effect.DamageType == DamageType.Magic ? "damage.magic" : "damage.physical"));
                case AbilityEffectKind.Heal:
                    return Fill(text("ability.effect.heal"), scaled);
                case AbilityEffectKind.Leap:
                    return text("ability.effect.leap");
                case AbilityEffectKind.Stun:
                    return Fill(text("ability.effect.stun"), Seconds(effect.Amount));
                case AbilityEffectKind.Root:
                    return Fill(text("ability.effect.root"), Seconds(effect.Amount));
                default:
                    throw new ArgumentOutOfRangeException(nameof(effect), effect.Kind, "Unknown ability effect kind.");
            }
        }

        private static float Seconds(int ticks)
        {
            return ticks / (float)SimulationRules.TICKS_PER_SECOND;
        }

        private static string Fill(string template, params object[] arguments)
        {
            return string.Format(CultureInfo.InvariantCulture, template, arguments);
        }
    }
}
