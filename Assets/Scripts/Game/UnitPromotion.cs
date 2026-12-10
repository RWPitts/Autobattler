using System;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// One of a unit's 2 promotion branches: the move it fights with from the branch pick (level 5), its 2 level-14
    /// upgrades (the mastery and a second upgrade), and the hint tag the card shows.
    /// </summary>
    [Serializable]
    public sealed class UnitPromotion
    {
        [SerializeField, Tooltip("The branch's move. It reshapes the unit's own move (target, shape, trigger or one extra effect), never its stats. Empty keeps the base move.")]
        private UnitMove move = new UnitMove();

        [SerializeField, Tooltip("The branch's first level-14 upgrade, its mastery: it deepens how the branch's move plays, not its numbers. Empty keeps the branch's move.")]
        private UnitMove mastered = new UnitMove();

        [SerializeField, Tooltip("The branch's second level-14 upgrade (step 5j.2). Empty: the mastery is the only option.")]
        private UnitMove secondUpgrade = new UnitMove();

        [SerializeField, Tooltip("Text key of the branch's hint tag in Text.csv, such as \"Answers dives\" or \"For a stacked lane\".")]
        private string hintKey;

        public UnitMove Move => move;
        public UnitMove Mastered => mastered;
        public UnitMove SecondUpgrade => secondUpgrade;
        public string HintKey => hintKey;

        /// <summary>Whether the branch has a second upgrade to offer beside its mastery.</summary>
        public bool HasSecondUpgrade => secondUpgrade != null && !secondUpgrade.IsEmpty;

        /// <summary>The move of an upgrade option (First: the mastery, Second: the second upgrade), or null for None.</summary>
        public UnitMove UpgradeOf(PickOption upgrade)
        {
            return upgrade == PickOption.First ? mastered : upgrade == PickOption.Second ? secondUpgrade : null;
        }
    }
}
