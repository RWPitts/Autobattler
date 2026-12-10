using System;
using System.Collections.Generic;
using System.Globalization;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// The words of a piece of gear: its name, its kind's tag, and one line per thing it does (each buff of a stat or
    /// combined piece, or an ability piece's trigger and effect), with the reason a line does nothing on a wearer.
    /// </summary>
    public static class GearText
    {
        private const string NAME_SUFFIX = ".name";
        private const string DESCRIPTION_SUFFIX = ".desc";

        public static string Name(GearCatalogEntry entry)
        {
            return GameText.Get(entry.Id);
        }

        /// <summary>The tag under the name: Masterwork, Ability piece or Combined; empty for a normal piece.</summary>
        public static string Tag(GearKind kind)
        {
            switch (kind)
            {
                case GearKind.Masterwork:
                    return GameText.Get("gear.tag.masterwork");
                case GearKind.Ability:
                    return GameText.Get("gear.tag.ability");
                case GearKind.Combined:
                    return GameText.Get("gear.tag.combined");
                default:
                    return string.Empty;
            }
        }

        /// <summary>One line per thing the piece does; each says whether it does nothing on <paramref name="wearer"/> (null: no wearer, every line counts).</summary>
        public static List<GearLine> Lines(GearPiece piece, UnitDefinition wearer = null)
        {
            var lines = new List<GearLine>();
            if (piece.Ability != null)
            {
                GearNoEffect reason = wearer == null ? GearNoEffect.None : GearUse.ReasonFor(piece.Ability, wearer);
                bool isOnceAFight = wearer != null && GearUse.FiresOnceAFight(piece.Ability, wearer);
                lines.Add(new GearLine(AbilityLine(piece.Id, piece.Ability), reason, isOnceAFight));
                return lines;
            }

            foreach (GearBuff buff in piece.Buffs)
            {
                GearNoEffect reason = wearer == null ? GearNoEffect.None : GearUse.ReasonFor(buff.Stat, wearer);
                lines.Add(new GearLine(GameText.Format(StatKey(buff.Stat), buff.Amount), reason));
            }

            return lines;
        }

        /// <summary>The "Once a fight" tag of a line whose piece fires at most once a fight on its wearer.</summary>
        public static string OnceAFightTag()
        {
            return GameText.Get("gear.tag.once_a_fight");
        }

        /// <summary>"No effect: passive move", or null when the piece does something.</summary>
        public static string NoEffectLine(GearNoEffect reason)
        {
            switch (reason)
            {
                case GearNoEffect.PassiveMove:
                    return GameText.Get("gear.no_effect.passive");
                case GearNoEffect.MoveHasNoAmount:
                    return GameText.Get("gear.no_effect.no_amount");
                default:
                    return null;
            }
        }

        /// <summary>The text key of a buff's line, which takes the amount.</summary>
        public static string StatKey(GearStat stat)
        {
            switch (stat)
            {
                case GearStat.AttackDamage:
                    return "gear.stat.attack_damage";
                case GearStat.AttackSpeed:
                    return "gear.stat.attack_speed";
                case GearStat.CritSooner:
                    return "gear.stat.crit_sooner";
                case GearStat.MaxHp:
                    return "gear.stat.max_hp";
                case GearStat.Armor:
                    return "gear.stat.armor";
                case GearStat.MagicResist:
                    return "gear.stat.magic_resist";
                case GearStat.MovePower:
                    return "gear.stat.move_power";
                case GearStat.StartingMana:
                    return "gear.stat.starting_mana";
                case GearStat.Lifesteal:
                    return "gear.stat.lifesteal";
                default:
                    throw new ArgumentOutOfRangeException(nameof(stat), stat, "Unknown gear stat.");
            }
        }

        /// <summary>The text key of an ability piece's line: its name key with <c>.desc</c> in place of <c>.name</c>. It takes the amount, the mana and the seconds.</summary>
        public static string DescriptionKey(string id)
        {
            string stem = id.EndsWith(NAME_SUFFIX, StringComparison.Ordinal) ? id.Substring(0, id.Length - NAME_SUFFIX.Length) : id;
            return stem + DESCRIPTION_SUFFIX;
        }

        private static string AbilityLine(string id, GearAbility ability)
        {
            float seconds = ability.Ticks / (float)SimulationRules.TICKS_PER_SECOND;
            return GameText.Format(DescriptionKey(id), ability.Amount, ability.Mana, seconds.ToString("0.#", CultureInfo.InvariantCulture));
        }
    }
}
