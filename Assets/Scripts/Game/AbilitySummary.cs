using System;
using System.Globalization;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// Builds the inspector's one-line description of a unit's ability, such as "At 60 mana: 90 magic damage to an area
    /// around the target", from the ability's effects. Amounts use the unit's star level. Every word comes from a
    /// Text.csv template (<c>ability.summary.*</c>, <c>ability.effect.*</c>), looked up through the function it is given.
    /// </summary>
    public static class AbilitySummary
    {
        /// <param name="text">Turns a text key into its template, such as <c>GameText.Get</c>.</param>
        public static string Build(UnitDefinition definition, int starLevel, Func<string, string> text)
        {
            AbilityDefinition ability = definition.Ability;
            if (ability == null)
            {
                return text("ability.summary.none");
            }

            string description = null;
            foreach (AbilityEffect effect in ability.Effects)
            {
                string phrase = Describe(effect, starLevel, text);
                description = description == null ? phrase : Fill(text("ability.summary.then"), description, phrase);
            }

            return Fill(text("ability.summary.format"), definition.MaxMana, description);
        }

        private static string Describe(AbilityEffect effect, int starLevel, Func<string, string> text)
        {
            int scaled = SimulationRules.ScaleByStars(effect.Amount, starLevel);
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
