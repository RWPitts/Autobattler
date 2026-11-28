using System;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>What one promotion card shows: the branch's move name, its line at the unit's rank, and the hint tag.</summary>
    public readonly struct PromotionCard
    {
        public PromotionCard(PromotionBranch branch, string name, string line, string hint)
        {
            Branch = branch;
            Name = name;
            Line = line;
            Hint = hint;
        }

        public PromotionBranch Branch { get; }
        public string Name { get; }
        public string Line { get; }
        public string Hint { get; }
    }

    /// <summary>The text of the promotion choice: each branch's card, and the note a training preview adds when it promotes or masters.</summary>
    public static class PromotionCards
    {
        /// <summary>The card of one of the unit's branches, described at <paramref name="rank"/>, with its text looked up through <paramref name="text"/>.</summary>
        public static PromotionCard For(UnitAsset asset, PromotionBranch branch, int rank, Func<string, string> text)
        {
            UnitDefinition definition = asset.ToDefinition(new MoveForm(branch, false));
            string nameKey = AbilitySummary.MoveNameKey(definition);
            string name = nameKey == null ? string.Empty : text(nameKey);
            string line = AbilitySummary.Build(definition, rank, text);
            UnitPromotion promotion = branch == PromotionBranch.First ? asset.FirstPromotion : asset.SecondPromotion;
            string hintKey = promotion?.HintKey;
            string hint = string.IsNullOrEmpty(hintKey) ? string.Empty : text(hintKey);
            return new PromotionCard(branch, name, line, hint);
        }

        /// <summary>The text key of the note a training preview adds when the training masters or unlocks a branch, or null when it does neither.</summary>
        public static string TrainNoteKey(TrainInfo preview)
        {
            if (preview.Masters)
            {
                return "promotion.ui.preview_masters";
            }

            return preview.UnlocksPromotion ? "promotion.ui.preview_promotes" : null;
        }
    }
}
