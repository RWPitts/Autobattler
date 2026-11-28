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
                string passiveKey = PassiveKey(definition.Passive, "line");
                return passiveKey == null ? text("ability.summary.none") : Fill(text(passiveKey), SimulationRules.ScaleByRank(definition.PassiveAmount, rank));
            }

            string description = ability.LineKey != null ? Fill(text(ability.LineKey), LineArguments(ability, rank)) : null;
            if (description == null)
            {
                foreach (AbilityEffect effect in ability.Effects)
                {
                    string phrase = Describe(effect, ability.Targeting, rank, text);
                    description = description == null ? phrase : Fill(text("ability.summary.then"), description, phrase);
                }
            }

            return Fill(text("ability.summary.format"), definition.MaxMana, description);
        }

        /// <summary>
        /// One number per effect, in order, for a move's own line: amounts at the unit's rank, durations in seconds, 0 for a
        /// leap or swap; then the shield-break stun's seconds, for a move with that rider.
        /// </summary>
        private static object[] LineArguments(AbilityDefinition ability, int rank)
        {
            bool hasRiderNumber = ability.Rider == AbilityRider.ShieldBreakStun;
            var arguments = new object[ability.Effects.Count + (hasRiderNumber ? 1 : 0)];
            if (hasRiderNumber)
            {
                arguments[arguments.Length - 1] = Seconds(ability.RiderAmount);
            }

            for (int i = 0; i < ability.Effects.Count; i++)
            {
                AbilityEffect effect = ability.Effects[i];
                switch (effect.Kind)
                {
                    case AbilityEffectKind.Stun:
                    case AbilityEffectKind.Root:
                    case AbilityEffectKind.Hex:
                        arguments[i] = Seconds(effect.Amount);
                        break;
                    case AbilityEffectKind.Summon:
                        arguments[i] = SimulationRules.ScaleByRank(effect.Summoned.MaxHp, rank);
                        break;
                    default:
                        arguments[i] = SimulationRules.ScaleByRank(effect.Amount, rank);
                        break;
                }
            }

            return arguments;
        }

        /// <summary>The text key of the name of the unit's one move (its ability, or failing that its passive), or null when it has none.</summary>
        public static string MoveNameKey(UnitDefinition definition)
        {
            return definition.Ability != null ? definition.Ability.Name : PassiveKey(definition.Passive, "name");
        }

        /// <summary>The key of a passive's name or line (<c>passive.guard.name</c>), or null for no passive.</summary>
        private static string PassiveKey(UnitPassive passive, string part)
        {
            switch (passive)
            {
                case UnitPassive.Backstab:
                    return "passive.backstab." + part;
                case UnitPassive.Guard:
                    return "passive.guard." + part;
                case UnitPassive.DeathWard:
                    return "passive.death_ward." + part;
                case UnitPassive.Thorns:
                    return "passive.thorns." + part;
                case UnitPassive.Rage:
                    return "passive.rage." + part;
                case UnitPassive.Deadeye:
                    return "passive.deadeye." + part;
                case UnitPassive.RimBurst:
                    return "passive.rime_burst." + part;
                case UnitPassive.Flank:
                    return "passive.flank." + part;
                case UnitPassive.Pickpocket:
                    return "passive.pickpocket." + part;
                case UnitPassive.Sentinel:
                    return "passive.sentinel." + part;
                case UnitPassive.Warden:
                    return "passive.warden." + part;
                case UnitPassive.Bulwark:
                    return "passive.bulwark." + part;
                case UnitPassive.Rampart:
                    return "passive.rampart." + part;
                default:
                    return null;
            }
        }

        private static string Describe(AbilityEffect effect, AbilityTargeting targeting, int rank, Func<string, string> text)
        {
            int scaled = SimulationRules.ScaleByRank(effect.Amount, rank);
            switch (effect.Kind)
            {
                case AbilityEffectKind.Damage:
                    return Fill(text(DamageTemplateKey(effect)), scaled, text(effect.DamageType == DamageType.Magic ? "damage.magic" : "damage.physical"));
                case AbilityEffectKind.Heal:
                    return Fill(text("ability.effect.heal"), scaled);
                case AbilityEffectKind.Leap:
                    return text("ability.effect.leap");
                case AbilityEffectKind.Stun:
                    return Fill(text("ability.effect.stun"), Seconds(effect.Amount));
                case AbilityEffectKind.Root:
                    return Fill(text("ability.effect.root"), Seconds(effect.Amount));
                case AbilityEffectKind.Shield:
                    return Fill(text(targeting == AbilityTargeting.SelfAndAdjacentAllies ? "ability.effect.shield_area" : "ability.effect.shield"), scaled);
                case AbilityEffectKind.Hex:
                    return Fill(text("ability.effect.hex"), Seconds(effect.Amount));
                case AbilityEffectKind.Poison:
                    return Fill(text("ability.effect.poison"), scaled, Seconds(SimulationRules.POISON_TICKS), Seconds(SimulationRules.POISON_PULSE_TICKS));
                case AbilityEffectKind.Summon:
                    return Fill(text("ability.effect.summon"), SimulationRules.ScaleByRank(effect.Summoned.MaxHp, rank));
                case AbilityEffectKind.Swap:
                    return text("ability.effect.swap");
                default:
                    throw new ArgumentOutOfRangeException(nameof(effect), effect.Kind, "Unknown ability effect kind.");
            }
        }

        private static string DamageTemplateKey(AbilityEffect effect)
        {
            switch (effect.Area)
            {
                case AbilityArea.Lane:
                    return "ability.effect.damage_lane";
                case AbilityArea.Row:
                    return "ability.effect.damage_row";
                default:
                    return effect.Radius > 0 ? "ability.effect.damage_area" : "ability.effect.damage";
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
