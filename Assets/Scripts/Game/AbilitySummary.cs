using System;
using System.Globalization;
using System.Text;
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
        /// One number per effect, in order, for a move's own line: amounts at the unit's rank, durations in seconds, a push's
        /// cells, a lifesteal's percent, a burn's (or burning cell's) damage per second at the unit's rank, a cleave's percent, 0 for a leap, swap or mana drain; then
        /// the rider's number, for a move whose rider has one (see <see cref="RiderArgument"/>).
        /// </summary>
        private static object[] LineArguments(AbilityDefinition ability, int rank)
        {
            object riderArgument = RiderArgument(ability, rank);
            var arguments = new object[ability.Effects.Count + (riderArgument != null ? 1 : 0)];
            if (riderArgument != null)
            {
                arguments[arguments.Length - 1] = riderArgument;
            }

            for (int i = 0; i < ability.Effects.Count; i++)
            {
                AbilityEffect effect = ability.Effects[i];
                switch (effect.Kind)
                {
                    case AbilityEffectKind.Stun:
                    case AbilityEffectKind.Root:
                    case AbilityEffectKind.Hex:
                    case AbilityEffectKind.Charm:
                    case AbilityEffectKind.Chill:
                    case AbilityEffectKind.ManaBlock:
                        arguments[i] = Seconds(effect.Amount);
                        break;
                    case AbilityEffectKind.Summon:
                        arguments[i] = SimulationRules.ScaleByRank(effect.Summoned.MaxHp, rank);
                        break;
                    case AbilityEffectKind.Push:
                        arguments[i] = Math.Abs(effect.Amount);
                        break;
                    case AbilityEffectKind.Lifesteal:
                    case AbilityEffectKind.AttackSpeedPerHit:
                        arguments[i] = effect.Amount;
                        break;
                    case AbilityEffectKind.BurnCell:
                        arguments[i] = BurnPerSecond(rank);
                        break;
                    case AbilityEffectKind.Burn:
                        arguments[i] = BurnPerSecond(rank);
                        break;
                    default:
                        arguments[i] = SimulationRules.ScaleByRank(effect.Amount, rank);
                        break;
                }
            }

            return arguments;
        }

        /// <summary>
        /// The rider's number on a move's line: the seconds of a shield-break stun, a shield's charm or Hold On, or a Spear Wall's
        /// Thorns damage at the unit's rank; null for a rider with no number.
        /// </summary>
        private static object RiderArgument(AbilityDefinition ability, int rank)
        {
            switch (ability.Rider)
            {
                case AbilityRider.ShieldBreakStun:
                case AbilityRider.ShieldCharm:
                case AbilityRider.HoldOn:
                    return Seconds(ability.RiderAmount);
                case AbilityRider.ShieldThorns:
                    return SimulationRules.ScaleByRank(TraitRules.DRUID_THORNBUSH_THORNS, rank);
                default:
                    return null;
            }
        }

        /// <summary>The text key of the name of the unit's one move (its ability, or failing that its passive), or null when it has none.</summary>
        public static string MoveNameKey(UnitDefinition definition)
        {
            return definition.Ability != null ? definition.Ability.Name : PassiveKey(definition.Passive, "name");
        }

        /// <summary>The key of a passive's name or line (<c>passive.guard.name</c>), or null for no passive.</summary>
        private static string PassiveKey(UnitPassive passive, string part)
        {
            return passive == UnitPassive.None ? null : "passive." + SnakeName(passive) + "." + part;
        }

        /// <summary>The passive's enum name in snake case (<c>DeathWard</c> is <c>death_ward</c>); Rime Burst's key keeps its full spelling.</summary>
        private static string SnakeName(UnitPassive passive)
        {
            if (passive == UnitPassive.RimBurst)
            {
                return "rime_burst";
            }

            var builder = new StringBuilder();
            foreach (char letter in passive.ToString())
            {
                if (char.IsUpper(letter) && builder.Length > 0)
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(letter));
            }

            return builder.ToString();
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
                case AbilityEffectKind.Push:
                    return Fill(text(effect.Amount > 0 ? "ability.effect.push" : "ability.effect.pull"), Math.Abs(effect.Amount));
                case AbilityEffectKind.Charm:
                    return Fill(text("ability.effect.charm"), Seconds(effect.Amount));
                case AbilityEffectKind.Chill:
                    return Fill(text("ability.effect.chill"), Seconds(effect.Amount));
                case AbilityEffectKind.Burn:
                    return Fill(text("ability.effect.burn"), BurnPerSecond(rank), Seconds(SimulationRules.BURN_TICKS));
                case AbilityEffectKind.DrainMana:
                    return text("ability.effect.drain_mana");
                case AbilityEffectKind.Arc:
                    return Fill(text("ability.effect.arc"), scaled);
                case AbilityEffectKind.Lifesteal:
                    return Fill(text("ability.effect.lifesteal"), effect.Amount);
                case AbilityEffectKind.ManaBlock:
                    return Fill(text("ability.effect.mana_block"), Seconds(effect.Amount));
                case AbilityEffectKind.Cleanse:
                    return text("ability.effect.cleanse");
                case AbilityEffectKind.BurnCell:
                    return Fill(text("ability.effect.burn_cell"), BurnPerSecond(rank), Seconds(SimulationRules.BURNING_CELL_TICKS));
                case AbilityEffectKind.AttackSpeedPerHit:
                    return Fill(text("ability.effect.attack_speed"), effect.Amount, Seconds(SimulationRules.CLEAVE_SPEED_TICKS));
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

        /// <summary>A move's burn deals the Emberborn pulse once a second, at the caster's rank.</summary>
        private static int BurnPerSecond(int rank)
        {
            return SimulationRules.ScaleByRank(TraitRules.EMBERBORN_BURN_PER_PULSE, rank);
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
