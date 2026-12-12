using System;
using System.Collections.Generic;
using System.Globalization;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// What a level-up shows: the stats the card gained over all the levels at once, and the highest ladder milestone those
    /// levels crossed, if any.
    /// </summary>
    public readonly struct LevelUpSummary
    {
        private LevelUpSummary(int level, int hpGain, int attackGain, LadderKind? unlock)
        {
            Level = level;
            HpGain = hpGain;
            AttackGain = attackGain;
            Unlock = unlock;
        }

        /// <summary>The level after.</summary>
        public int Level { get; }

        public int HpGain { get; }
        public int AttackGain { get; }

        /// <summary>The milestone crossed, or null between two milestones.</summary>
        public LadderKind? Unlock { get; }

        /// <summary>The summary of <paramref name="unit"/>'s rise from <paramref name="before"/> to its level now, <paramref name="after"/>.</summary>
        public static LevelUpSummary Of(UnitDefinition definition, OwnedUnit unit, int before, int after)
        {
            return Of(definition, UnitLadder.For(unit), before, after);
        }

        /// <param name="nodes">The unit's ladder at the level after, sorted by level.</param>
        public static LevelUpSummary Of(UnitDefinition definition, IReadOnlyList<LadderNode> nodes, int before, int after)
        {
            int hp = SimulationRules.ScaleByRank(definition.MaxHp, after) - SimulationRules.ScaleByRank(definition.MaxHp, before);
            int attack = SimulationRules.ScaleByRank(definition.AttackDamage, after) - SimulationRules.ScaleByRank(definition.AttackDamage, before);
            return new LevelUpSummary(after, hp, attack, Crossed(nodes, before, after));
        }

        /// <summary>The gained stats, "+32 HP" and "+2 attack" joined by <paramref name="separator"/>; a stat that gained nothing is left out.</summary>
        public string GainText(Func<string, string> text, string separator)
        {
            var parts = new List<string>(2);
            if (HpGain > 0)
            {
                parts.Add(string.Format(CultureInfo.InvariantCulture, text("levelup.gain_hp"), HpGain));
            }

            if (AttackGain > 0)
            {
                parts.Add(string.Format(CultureInfo.InvariantCulture, text("levelup.gain_attack"), AttackGain));
            }

            return string.Join(separator, parts);
        }

        /// <summary>The line naming what the crossed milestone brings ("Class upgrade!"), or null when none was crossed.</summary>
        public string UnlockText(Func<string, string> text)
        {
            return Unlock.HasValue ? text(UnlockKeyOf(Unlock.Value)) : null;
        }

        public static string UnlockKeyOf(LadderKind kind)
        {
            switch (kind)
            {
                case LadderKind.Branch: return "levelup.branch";
                case LadderKind.SecondSlot: return "levelup.second_slot";
                case LadderKind.ClassUpgrade: return "levelup.class_upgrade";
                case LadderKind.Upgrade: return "levelup.upgrade";
                case LadderKind.ThirdSlot: return "levelup.third_slot";
                case LadderKind.Capstone: return "levelup.capstone";
                case LadderKind.Ascension: return "levelup.ascension";
                case LadderKind.Legend: return "levelup.legend";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>The highest milestone above <paramref name="before"/> and up to <paramref name="after"/>. A pick already made (passed on by a copy) is nothing new.</summary>
        private static LadderKind? Crossed(IReadOnlyList<LadderNode> nodes, int before, int after)
        {
            LadderKind? crossed = null;
            foreach (LadderNode node in nodes)
            {
                bool isInRange = node.Level > before && node.Level <= after;
                if (isInRange && !(IsPick(node.Kind) && node.State == LadderState.Reached))
                {
                    crossed = node.Kind;
                }
            }

            return crossed;
        }

        private static bool IsPick(LadderKind kind)
        {
            return kind == LadderKind.Branch || kind == LadderKind.Upgrade || kind == LadderKind.Capstone || kind == LadderKind.Ascension;
        }
    }
}
