using System;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>What one promotion card shows: the option's name, its line, and the hint tag (branch cards only).</summary>
    public readonly struct PromotionCard
    {
        public PromotionCard(PickOption option, string name, string line, string hint)
        {
            Option = option;
            Name = name;
            Line = line;
            Hint = hint;
        }

        public PickOption Option { get; }
        public string Name { get; }
        public string Line { get; }
        public string Hint { get; }
    }

    /// <summary>The text of the promotion picks and the rules Ascension offers: each option's card, and the note a training preview adds when it opens a pick.</summary>
    public static class PromotionCards
    {
        /// <summary>The card of one of the unit's branches, described at <paramref name="rank"/>, with its text looked up through <paramref name="text"/>.</summary>
        public static PromotionCard ForBranch(UnitAsset asset, PickOption branch, int rank, Func<string, string> text)
        {
            (string name, string line) = MoveText(asset, new MoveForm(branch), rank, text);
            string hintKey = asset.PromotionOf(branch)?.HintKey;
            string hint = string.IsNullOrEmpty(hintKey) ? string.Empty : text(hintKey);
            return new PromotionCard(branch, name, line, hint);
        }

        /// <summary>The card of one upgrade of the unit's branch: the upgraded move's name and line at <paramref name="rank"/>, no hint.</summary>
        public static PromotionCard ForUpgrade(UnitAsset asset, PickOption branch, PickOption upgrade, int rank, Func<string, string> text)
        {
            (string name, string line) = MoveText(asset, new MoveForm(branch, upgrade), rank, text);
            return new PromotionCard(upgrade, name, line, string.Empty);
        }

        /// <summary>The card of one capstone of the unit's class: its name and line from the capstone catalog.</summary>
        public static PromotionCard ForCapstone(CapstoneCatalogAsset.Capstone capstone, PickOption option, Func<string, string> text)
        {
            string line = string.IsNullOrEmpty(capstone.LineKey) ? string.Empty : text(capstone.LineKey);
            return new PromotionCard(option, text(capstone.NameKey), line, string.Empty);
        }

        /// <summary>The card of one class rule Ascension offers: "&lt;class&gt; rule" and the rule's line.</summary>
        public static PromotionCard ForRule(UnitClass unitClass, Func<string, string> text)
        {
            return new PromotionCard(PickOption.None, ClassRuleText.Title(unitClass, text), ClassRuleText.BaseLine(unitClass, text), string.Empty);
        }

        /// <summary>The text key of the note a training preview adds when the training opens a promotion pick, or null when it does not.</summary>
        public static string TrainNoteKey(TrainInfo preview)
        {
            return preview.UnlocksPick ? "promotion.ui.preview_promotes" : null;
        }

        private static (string Name, string Line) MoveText(UnitAsset asset, MoveForm form, int rank, Func<string, string> text)
        {
            UnitDefinition definition = asset.ToDefinition(form);
            string nameKey = AbilitySummary.MoveNameKey(definition);
            string name = nameKey == null ? string.Empty : text(nameKey);
            return (name, AbilitySummary.Build(definition, rank, text));
        }
    }
}
