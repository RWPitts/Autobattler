namespace Autobattler.Run
{
    /// <summary>
    /// What training one unit does (or would do, for a preview), with a copy (used up) or a Training die face: the target
    /// gains <see cref="XpGained"/>, which may rank it up.
    /// </summary>
    public readonly struct TrainInfo
    {
        internal TrainInfo(CatalogEntry entry, Slot copy, Slot target, int xpGained, int rankBefore, int rankAfter, bool unlocksPick, int copyBonusLevels)
            : this(entry, copy, true, target, xpGained, rankBefore, rankAfter, unlocksPick, copyBonusLevels)
        {
        }

        private TrainInfo(CatalogEntry entry, Slot copy, bool hasCopy, Slot target, int xpGained, int rankBefore, int rankAfter, bool unlocksPick, int copyBonusLevels)
        {
            CopyBonusLevels = copyBonusLevels;
            HasCopy = hasCopy;
            UnlocksPick = unlocksPick;
            Entry = entry;
            Copy = copy;
            Target = target;
            XpGained = xpGained;
            RankBefore = rankBefore;
            RankAfter = rankAfter;
        }

        public CatalogEntry Entry { get; }

        /// <summary>Whether a copy was used up (<see cref="Copy"/>); false for a Training die face.</summary>
        public bool HasCopy { get; }

        /// <summary>The slot the used-up copy stood in; the target's own slot for a Training die face.</summary>
        public Slot Copy { get; }

        /// <summary>The slot of the unit that is trained.</summary>
        public Slot Target { get; }

        /// <summary>The XP the target gains: the training bonus plus everything a copy stood for.</summary>
        public int XpGained { get; }

        /// <summary>The bonus levels of the used-up copy (<see cref="OwnedUnit.BonusLevels"/>), each worth <see cref="RunRules.TRAINING_BONUS_PERCENT_PER_LEVEL"/> percent more training XP; 0 for a Training die face. Display only: <see cref="XpGained"/> already has them.</summary>
        public int CopyBonusLevels { get; }

        /// <summary>The training XP the copy's bonus levels add, in percent (0 when it had none).</summary>
        public int TrainingBonusPercent => CopyBonusLevels * RunRules.TRAINING_BONUS_PERCENT_PER_LEVEL;

        public int RankBefore { get; }
        public int RankAfter { get; }

        public bool RankedUp => RankAfter > RankBefore;

        /// <summary>The target crosses the level of a promotion pick it will have open (<see cref="OwnedUnit.NextPick"/>), so it may make it.</summary>
        public bool UnlocksPick { get; }

        /// <summary>A training by a Training die face: no copy is used up.</summary>
        internal static TrainInfo FromFace(CatalogEntry entry, Slot target, int xpGained, int rankBefore, int rankAfter, bool unlocksPick)
        {
            return new TrainInfo(entry, target, false, target, xpGained, rankBefore, rankAfter, unlocksPick, 0);
        }
    }
}
