using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One of a unit's 2 promotion branches: the move it fights with from <c>RunRules.PROMOTION_RANK</c>, the mastered move from <c>RunRules.MASTERY_RANK</c>, and the hint tag the card shows.</summary>
    [Serializable]
    public sealed class UnitPromotion
    {
        [SerializeField, Tooltip("The branch's move. It reshapes the unit's own move (target, shape, trigger or one extra effect), never its stats. Empty keeps the base move.")]
        private UnitMove move = new UnitMove();

        [SerializeField, Tooltip("The move at mastery: it deepens how the branch's move plays, not its numbers. Empty keeps the branch's move.")]
        private UnitMove mastered = new UnitMove();

        [SerializeField, Tooltip("Text key of the branch's hint tag in Text.csv, such as \"Answers dives\" or \"For a stacked lane\".")]
        private string hintKey;

        public UnitMove Move => move;
        public UnitMove Mastered => mastered;
        public string HintKey => hintKey;
    }
}
