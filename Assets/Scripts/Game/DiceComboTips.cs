using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// Explains a pair or a triple while one is on the Recruit dice, until the player has claimed a die of that kind of
    /// combo once. What was learned is kept in the settings storage, so each tip is taught once per player, not per run.
    /// </summary>
    public sealed class DiceComboTips
    {
        private const string PAIR_KEY = "dice_pair_tip_done";
        private const string TRIPLE_KEY = "dice_triple_tip_done";

        private readonly ISettingsStorage storage;

        public DiceComboTips(ISettingsStorage storage)
        {
            this.storage = storage;
        }

        /// <summary>The Text.csv key of the tip for the combo on the dice now, or null when there is none or it was learned.</summary>
        public string TipKey(DiceTray dice)
        {
            if (dice.IsTriple)
            {
                return IsLearned(TRIPLE_KEY) ? null : "dice.tip.triple";
            }

            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                if (dice.ComboAt(die) == DiceCombo.Pair)
                {
                    return IsLearned(PAIR_KEY) ? null : "dice.tip.pair";
                }
            }

            return null;
        }

        /// <summary>Remembers, for good, that the player claimed a die of this combo.</summary>
        public void MarkClaimed(DiceCombo combo)
        {
            if (combo == DiceCombo.None)
            {
                return;
            }

            storage.SetInt(combo == DiceCombo.Triple ? TRIPLE_KEY : PAIR_KEY, 1);
            storage.Flush();
        }

        private bool IsLearned(string key)
        {
            return storage.TryGetInt(key, out int learned) && learned == 1;
        }
    }
}
